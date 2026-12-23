import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { MedicalRecordsService } from './medical-records.service';

const server = setupServer();
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): MedicalRecordsService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(MedicalRecordsService);
}

describe('MedicalRecordsService', () => {
  it('asks for the requested evolutions page', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/medical-records/p-1/evolutions`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({ items: [], page: 2, pageSize: 20, total: 0 });
      }),
    );
    expect((await service().evolutions('p-1', 2)).ok).toBe(true);
    expect(url!.searchParams.get('page')).toBe('2');
  });

  it('reports 403 and 404 as failures with the status', async () => {
    server.use(
      http.get(`${API}/api/medical-records/p-1`, () => new HttpResponse(null, { status: 403 })),
      http.get(`${API}/api/medical-records/p-2`, () => new HttpResponse(null, { status: 404 })),
    );
    expect(await service().record('p-1')).toMatchObject({ ok: false, status: 403 });
    expect(await service().record('p-2')).toMatchObject({ ok: false, status: 404 });
  });
});
