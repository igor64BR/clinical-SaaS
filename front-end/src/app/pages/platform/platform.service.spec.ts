import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { auditItem, orgItem, overview, support } from '../../../testing/msw/platform';
import { PlatformService } from './platform.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

describe('PlatformService', () => {
  const service = new PlatformService();
  beforeEach(() => client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) }));

  it('lists organizations with search, status and paging, normalizing numbers', async () => {
    let query = '';
    server.use(
      http.get(`${API}/api/platform/organizations`, ({ request }) => {
        query = new URL(request.url).search;
        return HttpResponse.json({ items: [orgItem()], page: '2', pageSize: 20, total: '41' });
      }),
    );
    const result = await service.listOrganizations({
      search: 'sorriso',
      status: 'active',
      page: 2,
    });
    expect(query).toBe('?search=sorriso&status=active&page=2&pageSize=20');
    expect(result.ok && result.data).toMatchObject({ page: 2, pageSize: 20, total: 41 });
  });

  it('omits empty filters', async () => {
    let query = '';
    server.use(
      http.get(`${API}/api/platform/organizations`, ({ request }) => {
        query = new URL(request.url).search;
        return HttpResponse.json({ items: [], page: 1, pageSize: 20, total: 0 });
      }),
    );
    await service.listOrganizations({ search: '', status: '', page: 1 });
    expect(query).toBe('?page=1&pageSize=20');
  });

  it('reads the overview as plain numbers', async () => {
    server.use(
      http.get(`${API}/api/platform/overview`, () =>
        HttpResponse.json(overview({ activeUsers: '23' })),
      ),
    );
    const result = await service.overview();
    expect(result.ok && result.data.activeUsers).toBe(23);
  });

  it('sends the reason in the body for suspend, reactivate and support', async () => {
    const seen: string[] = [];
    server.use(
      http.post(`${API}/api/platform/organizations/org-1/suspend`, async ({ request }) => {
        seen.push(`suspend ${JSON.stringify(await request.json())} ${request.url.includes('?')}`);
        return new HttpResponse(null, { status: 204 });
      }),
      http.post(`${API}/api/platform/organizations/org-1/reactivate`, async ({ request }) => {
        seen.push(`reactivate ${JSON.stringify(await request.json())}`);
        return new HttpResponse(null, { status: 204 });
      }),
      http.post(`${API}/api/platform/organizations/org-1/support`, async ({ request }) => {
        seen.push(`support ${JSON.stringify(await request.json())} ${request.url.includes('?')}`);
        return HttpResponse.json(support());
      }),
    );
    expect((await service.suspend('org-1', 'Inadimplência longa')).ok).toBe(true);
    expect((await service.reactivate('org-1', 'Pagamento regularizado')).ok).toBe(true);
    expect((await service.openSupport('org-1', 'Chamado 4512 sobre acesso')).ok).toBe(true);
    expect(seen).toEqual([
      'suspend {"reason":"Inadimplência longa"} false',
      'reactivate {"reason":"Pagamento regularizado"}',
      'support {"reason":"Chamado 4512 sobre acesso"} false',
    ]);
  });

  it('keeps the status of a refused call (409 on create, 403 on read)', async () => {
    server.use(
      http.post(`${API}/api/platform/organizations`, () =>
        HttpResponse.json({ title: 'CNPJ or slug already in use' }, { status: 409 }),
      ),
      http.get(`${API}/api/platform/audit`, () => new HttpResponse(null, { status: 403 })),
    );
    const created = await service.createOrganization({
      legalName: 'A',
      name: 'A',
      cnpj: '11222333000181',
      slug: 'abc',
      adminEmail: 'a@b.com',
    });
    expect(created).toMatchObject({ ok: false, status: 409 });
    expect(await service.audit({ page: 1 })).toMatchObject({ ok: false, status: 403 });
  });

  it('queries the audit with org, kind and period filters', async () => {
    let query = '';
    server.use(
      http.get(`${API}/api/platform/audit`, ({ request }) => {
        query = new URL(request.url).search;
        return HttpResponse.json({ items: [auditItem()], page: 1, pageSize: 20, total: 1 });
      }),
    );
    await service.audit({
      organizationId: 'org-1',
      kind: 'denied',
      from: '2026-03-10T03:00:00.000Z',
      to: '2026-03-11T03:00:00.000Z',
      page: 1,
    });
    const params = new URLSearchParams(query);
    expect(params.get('organizationId')).toBe('org-1');
    expect(params.get('kind')).toBe('denied');
    expect(params.get('from')).toBe('2026-03-10T03:00:00.000Z');
    expect(params.get('to')).toBe('2026-03-11T03:00:00.000Z');
  });

  it('never writes the support result to browser storage', async () => {
    server.use(
      http.post(`${API}/api/platform/organizations/org-1/support`, () =>
        HttpResponse.json(support()),
      ),
    );
    const keys = () => [Object.keys(localStorage), Object.keys(sessionStorage)];
    const before = keys();
    await service.openSupport('org-1', 'Chamado 4512 sobre acesso');
    expect(keys()).toEqual(before);
  });
});
