import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API, patient } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { PatientsService, prefetchIndex } from './patients.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): PatientsService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(PatientsService);
}

describe('PatientsService', () => {
  it('sends the term and cursor to the search', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/patients`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({ items: [], nextCursor: null });
      }),
    );
    const result = await service().search('ana', 'c-2');
    expect(result.ok).toBe(true);
    expect(url!.searchParams.get('q')).toBe('ana');
    expect(url!.searchParams.get('cursor')).toBe('c-2');
    expect(url!.searchParams.get('pageSize')).toBe('10');
  });

  it('omits q and cursor for the recent list', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/patients`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({ items: [], nextCursor: 'next' });
      }),
    );
    const result = await service().search('');
    expect(result.ok && result.data.nextCursor).toBe('next');
    expect(url!.searchParams.has('q')).toBe(false);
    expect(url!.searchParams.has('cursor')).toBe(false);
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

  it('create bumps the version', async () => {
    server.use(
      http.post(`${API}/api/patients`, () => HttpResponse.json(patient(), { status: 201 })),
    );
    const svc = service();
    const result = await svc.create({} as never);
    expect(result.ok).toBe(true);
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

  it('returns status 0 when the network fails', async () => {
    server.use(http.get(`${API}/api/patients/p-1`, () => HttpResponse.error()));
    const result = await service().get('p-1');
    expect(!result.ok && result.status).toBe(0);
  });
});

describe('prefetchIndex', () => {
  it('points at the 5th item of the last loaded page', () => {
    expect(prefetchIndex(10, 0)).toBe(4);
    expect(prefetchIndex(20, 10)).toBe(14);
  });

  it('clamps to the last item on a short page and ignores empty lists', () => {
    expect(prefetchIndex(3, 0)).toBe(2);
    expect(prefetchIndex(0, 0)).toBe(-1);
  });
});
