import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { support } from '../../../testing/msw/platform';
import { translocoTesting } from '../../i18n/testing';
import { SupportPage } from './support.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const reasons: string[] = [];

function create() {
  reasons.length = 0;
  server.use(
    http.post(`${API}/api/platform/organizations/org-1/support`, async ({ request }) => {
      reasons.push(((await request.json()) as { reason: string }).reason);
      return HttpResponse.json(support());
    }),
  );
  TestBed.configureTestingModule({ imports: [translocoTesting()], providers: [provideRouter([])] });
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  const fixture = TestBed.createComponent(SupportPage);
  fixture.componentRef.setInput('id', 'org-1');
  return fixture.componentInstance;
}

describe('SupportPage', () => {
  it('does not call the API without a valid reason', async () => {
    const page = create();
    page.reason.set('curto');
    await page.open();
    expect(reasons).toEqual([]);
    expect(page.data()).toBeNull();
  });

  it('opens with the trimmed reason and keeps it for the banner', async () => {
    const page = create();
    page.reason.set('  Chamado 4512: acesso do admin  ');
    await page.open();
    expect(reasons).toEqual(['Chamado 4512: acesso do admin']);
    expect(page.data()?.team[0].fullName).toBe('Marina Duarte');
    expect(page.reasonUsed()).toBe('Chamado 4512: acesso do admin');
    expect(page.unitName('u-1')).toBe('Unidade Centro');
  });

  it('discards the result when the screen is left and asks for a new reason on return', async () => {
    const page = create();
    page.reason.set('Chamado 4512: acesso do admin');
    await page.open();
    expect(page.data()).not.toBeNull();

    page.ionViewWillLeave();
    expect(page.data()).toBeNull();
    expect(page.reason()).toBe('');
    expect(page.reasonUsed()).toBe('');

    page.ionViewWillEnter();
    await page.open();
    expect(reasons).toHaveLength(1);
    expect(page.data()).toBeNull();
  });

  it('discards on destroy and on "close access", which goes back to the organization', async () => {
    const page = create();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    page.reason.set('Chamado 4512: acesso do admin');
    await page.open();
    page.close();
    expect(page.data()).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/app/organizacoes', 'org-1']);

    page.reason.set('Chamado 4513: segundo acesso');
    await page.open();
    page.ngOnDestroy();
    expect(page.data()).toBeNull();
  });

  it('keeps nothing in browser storage', async () => {
    const page = create();
    const before = [Object.keys(localStorage), Object.keys(sessionStorage)];
    page.reason.set('Chamado 4512: acesso do admin');
    await page.open();
    expect([Object.keys(localStorage), Object.keys(sessionStorage)]).toEqual(before);
    expect(JSON.stringify(history.state ?? {})).not.toContain('Marina');
  });

  it('shows a failure and lets the user retry; 403 goes to the forbidden page', async () => {
    const page = create();
    server.use(
      http.post(`${API}/api/platform/organizations/org-1/support`, () => HttpResponse.error()),
    );
    page.reason.set('Chamado 4512: acesso do admin');
    await page.open();
    expect(page.failed()).toBe(true);
    expect(page.reason()).toBe('Chamado 4512: acesso do admin');

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    server.use(
      http.post(
        `${API}/api/platform/organizations/org-1/support`,
        () => new HttpResponse(null, { status: 403 }),
      ),
    );
    await page.open();
    expect(navigate).toHaveBeenCalledWith(['/app/sem-permissao']);
  });
});
