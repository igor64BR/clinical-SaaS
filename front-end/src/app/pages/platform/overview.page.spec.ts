import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { overview } from '../../../testing/msw/platform';
import { translocoTesting } from '../../i18n/testing';
import { OverviewPage } from './overview.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function create(): OverviewPage {
  TestBed.configureTestingModule({ imports: [translocoTesting()], providers: [provideRouter([])] });
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.runInInjectionContext(() => new OverviewPage());
}

describe('OverviewPage', () => {
  it('shows the five counts formatted in pt-BR', async () => {
    server.use(
      http.get(`${API}/api/platform/overview`, () =>
        HttpResponse.json(overview({ appointmentsThisMonth: 1310 })),
      ),
    );
    const page = create();
    await page.load();
    expect(page.cards().map((c) => c.key)).toEqual([
      'activeOrganizations',
      'suspendedOrganizations',
      'activeUsers',
      'appointmentsThisMonth',
      'paymentsThisMonth',
    ]);
    expect(page.cards().find((c) => c.key === 'appointmentsThisMonth')?.value).toBe('1.310');
  });

  it('shows the error state on failure and recovers on retry', async () => {
    server.use(http.get(`${API}/api/platform/overview`, () => HttpResponse.error()));
    const page = create();
    await page.load();
    expect(page.failed()).toBe(true);
    server.use(http.get(`${API}/api/platform/overview`, () => HttpResponse.json(overview())));
    await page.load();
    expect(page.failed()).toBe(false);
    expect(page.data()?.activeOrganizations).toBe(4);
  });

  it('sends a 403 to the forbidden page', async () => {
    server.use(
      http.get(`${API}/api/platform/overview`, () => new HttpResponse(null, { status: 403 })),
    );
    const page = create();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    await page.load();
    expect(navigate).toHaveBeenCalledWith(['/app/sem-permissao']);
  });
});
