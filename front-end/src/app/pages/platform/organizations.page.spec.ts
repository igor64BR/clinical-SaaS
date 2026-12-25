import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { orgItem } from '../../../testing/msw/platform';
import { translocoTesting } from '../../i18n/testing';
import { OrganizationsPage, SEARCH_DEBOUNCE_MS } from './organizations.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => {
  server.resetHandlers();
  vi.useRealTimers();
});
afterAll(() => server.close());

const queries: URLSearchParams[] = [];

function page(total = 45) {
  server.use(
    http.get(`${API}/api/platform/organizations`, ({ request }) => {
      const params = new URL(request.url).searchParams;
      queries.push(params);
      const number = Number(params.get('page'));
      const items = Array.from({ length: Math.min(20, total - (number - 1) * 20) }, (_, i) =>
        orgItem({ id: `org-${number}-${i}`, name: `Clínica ${number}-${i}` }),
      );
      return HttpResponse.json({ items, page: number, pageSize: 20, total });
    }),
  );
}

function create(): OrganizationsPage {
  queries.length = 0;
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [provideRouter([])],
  });
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.runInInjectionContext(() => new OrganizationsPage());
}

describe('OrganizationsPage', () => {
  it('loads the first page and shows ready state', async () => {
    page();
    const p = create();
    expect(p.tableState()).toBe('loading');
    await p.reload();
    expect(p.tableState()).toBe('ready');
    expect(p.rows()).toHaveLength(20);
    expect(p.pages()).toBe(3);
  });

  it('appends the next page on load more (360) and stops at the end', async () => {
    page(45);
    const p = create();
    await p.reload();
    await p.loadMore();
    await p.loadMore();
    expect(p.rows()).toHaveLength(45);
    expect(p.hasMore()).toBe(false);
    await p.loadMore();
    expect(queries).toHaveLength(3);
  });

  it('replaces the rows when paging (1280)', async () => {
    page(45);
    const p = create();
    await p.reload();
    await p.goTo(2);
    expect(p.rows()[0].id).toBe('org-2-0');
    expect(p.page()).toBe(2);
  });

  it('debounces the search by 300 ms and restarts at page 1', async () => {
    page();
    const p = create();
    await p.reload();
    queries.length = 0;
    vi.useFakeTimers();
    p.onSearch('sor');
    vi.advanceTimersByTime(SEARCH_DEBOUNCE_MS - 1);
    p.onSearch('sorriso');
    vi.advanceTimersByTime(SEARCH_DEBOUNCE_MS - 1);
    expect(queries).toHaveLength(0);
    vi.advanceTimersByTime(1);
    vi.useRealTimers();
    await vi.waitFor(() => expect(queries).toHaveLength(1));
    expect(queries[0].get('search')).toBe('sorriso');
    expect(queries[0].get('page')).toBe('1');
  });

  it('filters by status right away', async () => {
    page();
    const p = create();
    p.onStatus('suspended');
    await vi.waitFor(() => expect(queries.at(-1)?.get('status')).toBe('suspended'));
  });

  it('shows the empty state with the filter hint and the error state with retry', async () => {
    server.use(
      http.get(`${API}/api/platform/organizations`, () =>
        HttpResponse.json({ items: [], page: 1, pageSize: 20, total: 0 }),
      ),
    );
    const p = create();
    await p.reload();
    expect(p.tableState()).toBe('empty');
    expect(p.emptyTitleKey()).toBe('platform.organizations.emptyFirst');
    p.search.set('xyz');
    expect(p.emptyTitleKey()).toBe('platform.organizations.empty');

    server.use(http.get(`${API}/api/platform/organizations`, () => HttpResponse.error()));
    await p.reload();
    expect(p.tableState()).toBe('error');
  });

  it('sends a 403 to the forbidden page', async () => {
    server.use(
      http.get(`${API}/api/platform/organizations`, () => new HttpResponse(null, { status: 403 })),
    );
    const p = create();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    await p.reload();
    expect(navigate).toHaveBeenCalledWith(['/app/sem-permissao']);
  });

  it('opens the detail page of a row', async () => {
    page();
    const p = create();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    p.open(orgItem({ id: 'org-9' }));
    expect(navigate).toHaveBeenCalledWith(['/app/organizacoes', 'org-9']);
  });

  it('never exposes identified clinical fields from a leaky list payload', async () => {
    server.use(
      http.get(`${API}/api/platform/organizations`, () =>
        HttpResponse.json({
          items: [
            {
              ...orgItem({ id: 'org-x' }),
              ...{
                patientName: 'Maria Paciente Sigilosa',
                cpf: '123.456.789-09',
                medicalRecord: 'PRONTUARIO-XYZ',
                diagnosis: 'CID-SIGILO',
              },
            },
          ],
          page: 1,
          pageSize: 20,
          total: 1,
        }),
      ),
    );
    const p = create();
    await p.reload();
    const serialized = JSON.stringify(p.rows());
    expect(p.rows()).toHaveLength(1);
    for (const v of ['Maria Paciente Sigilosa', '123.456.789-09', 'PRONTUARIO-XYZ', 'CID-SIGILO']) {
      expect(serialized).not.toContain(v);
    }
  });
});
