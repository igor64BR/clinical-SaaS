import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { DentistryService } from './dentistry.service';

const server = setupServer();
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): DentistryService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(DentistryService);
}

describe('DentistryService', () => {
  it('asks for the dentition and the date of the view', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/dentistry/patients/p-1/odontogram`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({ at: '', dentition: 'deciduous', teeth: [], planned: [] });
      }),
    );
    const result = await service().odontogram('p-1', 'deciduous', '2026-03-05T13:00:00.000Z');
    expect(result.ok).toBe(true);
    expect(url!.searchParams.get('dentition')).toBe('deciduous');
    expect(url!.searchParams.get('at')).toBe('2026-03-05T13:00:00.000Z');
  });

  it('omits the date for the current state', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/dentistry/patients/p-1/odontogram`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({ at: '', dentition: 'permanent', teeth: [], planned: [] });
      }),
    );
    await service().odontogram('p-1', 'permanent');
    expect(url!.searchParams.has('at')).toBe(false);
  });

  it('posts the batch with its evolution', async () => {
    let body: unknown;
    server.use(
      http.post(`${API}/api/dentistry/patients/p-1/odontogram/entries`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json([], { status: 201 });
      }),
    );
    const batch = { evolutionId: 'e-1', items: [] };
    expect((await service().saveEntries('p-1', batch)).ok).toBe(true);
    expect(body).toEqual(batch);
  });

  it('voids an entry with the trimmed reason', async () => {
    let body: unknown;
    server.use(
      http.post(
        `${API}/api/dentistry/patients/p-1/odontogram/entries/e-1/void`,
        async ({ request }) => {
          body = await request.json();
          return HttpResponse.json({ id: 'v-1' }, { status: 201 });
        },
      ),
    );
    expect((await service().voidEntry('p-1', 'e-1', '  Dente errado  ')).ok).toBe(true);
    expect(body).toEqual({ reason: 'Dente errado' });
  });

  it('reports an already voided entry as 409', async () => {
    server.use(
      http.post(`${API}/api/dentistry/patients/p-1/odontogram/entries/e-1/void`, () =>
        HttpResponse.json({ title: 'entry-already-voided' }, { status: 409 }),
      ),
    );
    expect(await service().voidEntry('p-1', 'e-1', 'Dente errado')).toMatchObject({
      ok: false,
      status: 409,
    });
  });

  it('reports 403 with the status', async () => {
    server.use(
      http.get(
        `${API}/api/dentistry/patients/p-1/odontogram/teeth/36/history`,
        () => new HttpResponse(null, { status: 403 }),
      ),
    );
    expect(await service().history('p-1', 36)).toMatchObject({ ok: false, status: 403 });
  });

  it('sends If-Match on draft save only when a version is known', async () => {
    const headers: (string | null)[] = [];
    server.use(
      http.put(`${API}/api/dentistry/patients/p-1/odontogram/draft`, ({ request }) => {
        headers.push(request.headers.get('If-Match'));
        return headers.length === 1
          ? HttpResponse.json({ items: [], version: 1, updatedAt: '2026-03-05T13:00:00Z' })
          : new HttpResponse(null, { status: 204 });
      }),
    );
    const svc = service();
    const created = await svc.saveDraft('p-1', [], null);
    const deleted = await svc.saveDraft('p-1', [], '1');
    expect(headers).toEqual([null, '1']);
    expect(created.ok && created.data?.version).toBe(1);
    expect(deleted.ok).toBe(true);
  });

  it('reports 404 on a missing draft and 412 on a stale save', async () => {
    server.use(
      http.get(
        `${API}/api/dentistry/patients/p-1/odontogram/draft`,
        () => new HttpResponse(null, { status: 404 }),
      ),
      http.put(
        `${API}/api/dentistry/patients/p-1/odontogram/draft`,
        () => new HttpResponse(null, { status: 412 }),
      ),
    );
    const svc = service();
    expect(await svc.draft('p-1')).toMatchObject({ ok: false, status: 404 });
    expect(await svc.saveDraft('p-1', [], '1')).toMatchObject({ ok: false, status: 412 });
  });
});
