import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { privacyRequest } from '../../../testing/msw/privacy';
import { client } from '../../api/generated/client.gen';
import { PrivacyService } from './privacy.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): PrivacyService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(PrivacyService);
}

describe('PrivacyService', () => {
  it('downloads the export as a blob', async () => {
    server.use(
      http.get(`${API}/api/me/privacy/exports/e-1`, () =>
        HttpResponse.text('{"patient":{}}', { headers: { 'Content-Type': 'application/json' } }),
      ),
    );
    const result = await service().downloadExport('e-1');
    expect(result.ok).toBe(true);
    if (result.ok) {
      expect(result.data).toBeInstanceOf(Blob);
      expect(await result.data.text()).toBe('{"patient":{}}');
    }
  });

  it('reports an expired export as 410', async () => {
    server.use(
      http.get(`${API}/api/me/privacy/exports/e-1`, () => new HttpResponse(null, { status: 410 })),
    );
    expect(await service().downloadExport('e-1')).toMatchObject({ ok: false, status: 410 });
  });

  it('asks the queue by status and page', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/privacy-requests`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({ page: 2, pageSize: 20, total: 1, items: [privacyRequest()] });
      }),
    );
    const result = await service().queue('done', 2);
    expect(result.ok).toBe(true);
    expect(url!.searchParams.get('status')).toBe('done');
    expect(url!.searchParams.get('page')).toBe('2');
  });

  it('sends confirm=true only for the erasure resolve', async () => {
    const bodies: unknown[] = [];
    server.use(
      http.post(`${API}/api/privacy-requests/req-1/resolve`, async ({ request }) => {
        bodies.push(await request.json());
        return HttpResponse.json(privacyRequest({ status: 'done' }));
      }),
    );
    const svc = service();
    await svc.resolve('req-1', 'Feito.');
    await svc.resolve('req-1', '', true);
    expect(bodies).toEqual([
      { response: 'Feito.', confirm: null },
      { response: null, confirm: true },
    ]);
  });

  it('finds a request by id across the status lists when it was not seen', async () => {
    server.use(
      http.get(`${API}/api/privacy-requests`, ({ request }) => {
        const status = new URL(request.url).searchParams.get('status');
        const items = status === 'rejected' ? [privacyRequest({ id: 'req-9', status })] : [];
        return HttpResponse.json({ page: 1, pageSize: 100, total: items.length, items });
      }),
    );
    expect((await service().find('req-9'))?.status).toBe('rejected');
    expect(await service().find('nope')).toBeNull();
  });

  it('returns the link error status for the account block', async () => {
    server.use(
      http.post(
        `${API}/api/patients/p-1/account-link`,
        () => new HttpResponse(null, { status: 404 }),
      ),
    );
    expect(await service().linkAccount('p-1', 'a@b.com')).toMatchObject({ ok: false, status: 404 });
  });
});
