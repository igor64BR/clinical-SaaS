import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API, patient } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { PatientsService } from './patients.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): PatientsService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(PatientsService);
}

describe('PatientsService', () => {
  it('sends the term and page to the search', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/patients`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({ items: [], page: 2, pageSize: 20, total: 0 });
      }),
    );
    const result = await service().search('ana', 2);
    expect(result.ok).toBe(true);
    expect(url!.searchParams.get('q')).toBe('ana');
    expect(url!.searchParams.get('page')).toBe('2');
  });

  it('create returns field errors from a 400 and does not bump the version', async () => {
    server.use(
      http.post(`${API}/api/patients`, () =>
        HttpResponse.json({ errors: { cpf: ['bad'] } }, { status: 400 }),
      ),
    );
    const svc = service();
    const result = await svc.create({} as never);
    expect(result).toEqual({ ok: false, status: 400, errors: { cpf: ['bad'] } });
    expect(svc.version()).toBe(0);
  });

  it('create remembers the patient and bumps the version', async () => {
    server.use(
      http.post(`${API}/api/patients`, () => HttpResponse.json(patient(), { status: 201 })),
    );
    const svc = service();
    const result = await svc.create({} as never);
    expect(result.ok).toBe(true);
    expect(svc.recent().map((p) => p.id)).toEqual(['p-1']);
    expect(svc.version()).toBe(1);
  });

  it('reports 409 as a failed outcome', async () => {
    server.use(
      http.put(`${API}/api/patients/p-1/document`, () =>
        HttpResponse.json({ title: 'dup' }, { status: 409 }),
      ),
    );
    const result = await service().changeDocument('p-1', '52998224725');
    expect(result.ok).toBe(false);
    expect(!result.ok && result.status).toBe(409);
  });

  it('treats an empty 204 as success for guardian removal', async () => {
    server.use(
      http.delete(
        `${API}/api/patients/p-1/guardians/g-1`,
        () => new HttpResponse(null, { status: 204 }),
      ),
    );
    expect((await service().removeGuardian('p-1', 'g-1')).ok).toBe(true);
  });

  it('keeps the recent list unique and capped', () => {
    const svc = service();
    for (let i = 0; i < 12; i++) svc.remember(patient({ id: `p-${i % 10}` }));
    expect(svc.recent().length).toBe(8);
    expect(new Set(svc.recent().map((p) => p.id)).size).toBe(8);
  });

  it('returns status 0 when the network fails', async () => {
    server.use(http.get(`${API}/api/patients/p-1`, () => HttpResponse.error()));
    const result = await service().get('p-1');
    expect(!result.ok && result.status).toBe(0);
  });
});
