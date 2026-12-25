import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { SessionStore } from '../../core/session/session.store';
import { API, session } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { auditItem, orgItem } from '../../../testing/msw/platform';
import { translocoTesting } from '../../i18n/testing';
import { PlatformAuditPage } from './platform-audit.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const queries: URLSearchParams[] = [];
let lastFixture: ComponentFixture<PlatformAuditPage>;

function create(param?: string): PlatformAuditPage {
  queries.length = 0;
  server.use(
    http.get(`${API}/api/platform/organizations`, () =>
      HttpResponse.json({
        items: [
          orgItem({ id: 'org-1', name: 'Clínica Sorriso Vivo' }),
          orgItem({ id: 'org-2', name: 'Odonto Vida' }),
        ],
        page: 1,
        pageSize: 100,
        total: 2,
      }),
    ),
    http.get(`${API}/api/platform/audit`, ({ request }) => {
      const params = new URL(request.url).searchParams;
      queries.push(params);
      const only = params.get('organizationId');
      const items = [
        auditItem({ id: 'e1', organizationId: 'org-1' }),
        auditItem({ id: 'e2', organizationId: 'org-2', result: 'denied' }),
      ].filter((item) => !only || item.organizationId === only);
      return HttpResponse.json({ items, page: 1, pageSize: 20, total: items.length });
    }),
  );
  TestBed.configureTestingModule({ imports: [translocoTesting()], providers: [provideRouter([])] });
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  const fixture = TestBed.createComponent(PlatformAuditPage);
  lastFixture = fixture;
  if (param) fixture.componentRef.setInput('organizationId', param);
  return fixture.componentInstance;
}

describe('PlatformAuditPage', () => {
  it('lists events with readable actions, organization names and short actor ids', async () => {
    const page = create();
    await page.start();
    const [, action, org, , actor] = page.columns().map((col) => col.render);
    const row = page.rows()[0];
    expect(action!(row)).toBe('Suspendeu organização');
    expect(org!(row)).toBe('Clínica Sorriso Vivo');
    expect(actor!(row)).toBe('Ator 0198a1b2');
    expect(page.tableState()).toBe('ready');
  });

  it('shows "você" when the actor is the signed-in user', async () => {
    const page = create();
    const store = TestBed.inject(SessionStore);
    vi.spyOn(store, 'userId').mockReturnValue('0198a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b');
    await page.start();
    const actor = page.columns()[4].render!;
    expect(actor(page.rows()[0])).toBe('você');
    expect(session().accessToken).toBeTruthy();
  });

  it('opens already filtered by the organization of the detail page and shows it in the filter', async () => {
    const page = create('org-2');
    page.ionViewWillEnter();
    await vi.waitFor(() => expect(page.tableState()).toBe('ready'));
    expect(queries.at(-1)?.get('organizationId')).toBe('org-2');
    expect(page.rows().map((r) => r.id)).toEqual(['e2']);
    expect(page.orgFilter()).toBe('org-2');
    expect(page.organizationOptions().some((o) => o.id === 'org-2')).toBe(true);
    expect(page.filtered()).toBe(true);
  });

  it('turns the day filters into an exclusive-end range and the kind filter into a query', async () => {
    const page = create();
    await page.start();
    page.from.set('2026-03-10');
    page.to.set('2026-03-12');
    page.kind.set('denied');
    await page.reload();
    const query = queries.at(-1)!;
    expect(query.get('kind')).toBe('denied');
    expect(new Date(query.get('from')!).getTime()).toBe(new Date(2026, 2, 10).getTime());
    expect(new Date(query.get('to')!).getTime()).toBe(new Date(2026, 2, 13).getTime());
  });

  it('clears every filter and reloads from page 1', async () => {
    const page = create('org-1');
    page.orgFilter.set('org-1');
    page.kind.set('platform');
    page.clear();
    await vi.waitFor(() => expect(queries.length).toBeGreaterThan(0));
    expect(page.filtered()).toBe(false);
    expect(queries.at(-1)?.get('organizationId')).toBeNull();
  });

  it('shows the empty state and the error state', async () => {
    const page = create();
    server.use(
      http.get(`${API}/api/platform/audit`, () =>
        HttpResponse.json({ items: [], page: 1, pageSize: 20, total: 0 }),
      ),
    );
    await page.reload();
    expect(page.tableState()).toBe('empty');
    server.use(http.get(`${API}/api/platform/audit`, () => HttpResponse.error()));
    await page.reload();
    expect(page.tableState()).toBe('error');
  });

  it('labels denied events and unknown organizations without leaking anything else', async () => {
    const page = create();
    server.use(
      http.get(`${API}/api/platform/audit`, () =>
        HttpResponse.json({
          items: [
            auditItem({
              kind: 'denied',
              action: 'patients.read',
              organizationId: 'aaaaaaaa-0000-0000-0000-000000000000',
              result: 'denied',
              reason: null,
            }),
          ],
          page: 1,
          pageSize: 20,
          total: 1,
        }),
      ),
    );
    await page.start();
    const cols = page.columns();
    const row = page.rows()[0];
    expect(cols[1].render!(row)).toBe('Acesso negado');
    expect(cols[2].render!(row)).toBe('Organização aaaaaaaa');
    expect(cols[3].badge!(row)).toEqual({ tone: 'critical', label: 'Negado' });
  });

  it('filters by actor, offering "você" and the admins seen in the trail', async () => {
    const page = create();
    vi.spyOn(TestBed.inject(SessionStore), 'userId').mockReturnValue('me-0000-0000');
    await page.start();
    const other = '0198a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b';
    expect(page.actorOptions().map((o) => o.label)).toContain('Ator 0198a1b2');
    page.onActor(other);
    await vi.waitFor(() => expect(queries.at(-1)?.get('actorUserId')).toBe(other));
    expect(page.filtered()).toBe(true);
    page.clear();
    await vi.waitFor(() => expect(queries.at(-1)?.has('actorUserId')).toBe(false));
  });

  it('shows the loading skeleton before the trail arrives', () => {
    const page = create();
    expect(page.tableState()).toBe('loading');
  });

  it('never puts clinical data from the payload in the DOM', async () => {
    const page = create();
    server.use(
      http.get(`${API}/api/platform/audit`, () =>
        HttpResponse.json({
          items: [
            {
              ...auditItem({
                reason: 'Suporte: paciente CPF 123.456.789-09, prontuário 4471823, maria@x.com',
              }),
              patientName: 'Maria Aparecida Souza',
              cpf: '98765432100',
              medicalRecord: 'PRONT-55821',
              payload: { patientName: 'Maria Aparecida Souza', diagnosis: 'Periodontite' },
            },
          ],
          page: 1,
          pageSize: 20,
          total: 1,
        }),
      ),
    );
    const fixture = lastFixture;
    await page.start();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Suporte');
    for (const leak of [
      'Maria Aparecida',
      '123.456.789-09',
      '98765432100',
      '4471823',
      'PRONT-55821',
      'maria@x.com',
      'Periodontite',
    ]) {
      expect(text).not.toContain(leak);
    }
  });

  it('maps the "everything" option of the selects back to no filter', async () => {
    const page = create();
    page.orgFilter.set('org-1');
    page.kind.set('denied');
    page.onOrganization('all');
    page.onKind('all');
    await vi.waitFor(() => expect(queries.length).toBeGreaterThan(1));
    expect(page.orgFilter()).toBe('');
    expect(page.kind()).toBe('');
    expect(queries.at(-1)?.get('kind')).toBeNull();
  });
});
