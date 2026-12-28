import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { SessionStore } from '../../core/session/session.store';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { translocoTesting } from '../../i18n/testing';
import { IndicatorsPage } from './indicators.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const period = (over: Record<string, unknown> = {}) => ({
  from: '2026-12-01',
  to: '2026-12-31',
  suppressed: false,
  scheduled: 112,
  completed: 90,
  cancelledByPatient: 5,
  cancelledByClinic: 1,
  noShows: 3,
  occupancyPercent: 72.4,
  revenueCents: 123456,
  averageTicketCents: 5000,
  newPatients: 8,
  ...over,
});

async function render(indicators: () => Response, prefs?: () => Response) {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  let hits = 0;
  server.use(
    http.get(`${API}/api/indicators/preferences`, () =>
      prefs
        ? prefs()
        : HttpResponse.json({
            period: 'quarter',
            clinicianUserId: null,
            serviceId: null,
            from: null,
            to: null,
          }),
    ),
    http.get(`${API}/api/indicators`, () => {
      hits++;
      return indicators();
    }),
    http.get(`${API}/api/scheduling/clinicians`, () => HttpResponse.json([])),
    http.get(`${API}/api/catalog/services`, () => HttpResponse.json([])),
  );
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([]),
      {
        provide: SessionStore,
        useValue: { activeUnit: signal({ id: 'unit-1', name: 'Centro', isActive: true }) },
      },
    ],
  });
  const fixture = TestBed.createComponent(IndicatorsPage);
  fixture.detectChanges();
  await vi.waitFor(() => expect(hits).toBeGreaterThan(0));
  await fixture.whenStable();
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-skeleton-list')).toBeNull();
  });
  return fixture.nativeElement as HTMLElement;
}

describe('IndicatorsPage', () => {
  it('shows cards with signed variation and revenue when the API sends it', async () => {
    const el = await render(() =>
      HttpResponse.json({
        period: 'quarter',
        role: 'admin',
        current: period(),
        previous: period({ scheduled: 100, noShows: 0 }),
      }),
    );
    const cards = el.querySelector('.cards')!.textContent!;
    expect(cards).toContain('Receita');
    expect(cards).toContain('R$ 1.234,56');
    expect(cards).toContain('+12%');
    expect(cards).toContain('novo');
    expect(el.querySelector('.chart')!.getAttribute('aria-hidden')).toBe('true');
  });

  it('hides revenue and ticket when the API sends null (secretary)', async () => {
    const el = await render(() =>
      HttpResponse.json({
        period: 'quarter',
        role: 'secretary',
        current: period({ revenueCents: null, averageTicketCents: null }),
        previous: period({ revenueCents: null, averageTicketCents: null }),
      }),
    );
    const cards = el.querySelector('.cards')!.textContent!;
    expect(cards).not.toContain('Receita');
    expect(cards).not.toContain('Ticket');
    expect(cards).toContain('Agendadas');
  });

  it('shows "Dados insuficientes" instead of zeros when suppressed', async () => {
    const empty = {
      suppressed: true,
      scheduled: null,
      completed: null,
      cancelledByPatient: null,
      cancelledByClinic: null,
      noShows: null,
      occupancyPercent: null,
      revenueCents: null,
      averageTicketCents: null,
      newPatients: null,
    };
    const el = await render(() =>
      HttpResponse.json({
        period: 'month',
        role: 'admin',
        current: period(empty),
        previous: period(empty),
      }),
    );
    expect(el.textContent).toContain('Dados insuficientes');
    expect(el.querySelector('.cards')!.textContent).not.toMatch(/\b0\b/);
  });

  it('puts Limpar and Aplicar in the filter row on desktop', async () => {
    const original = globalThis.matchMedia;
    globalThis.matchMedia = ((q: string) => ({
      matches: true,
      media: q,
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
    })) as unknown as typeof matchMedia;
    try {
      const el = await render(() => HttpResponse.json(null, { status: 500 }));
      const buttons = el.querySelectorAll('.filters > .actions ion-button');
      expect(buttons.length).toBe(2);
    } finally {
      globalThis.matchMedia = original;
    }
  });

  it('shows the forbidden state on 403', async () => {
    const el = await render(() => new HttpResponse(null, { status: 403 }));
    expect(el.textContent).toContain('Sem acesso aos indicadores');
  });

  it('shows the error state on 500', async () => {
    const el = await render(() => new HttpResponse(null, { status: 500 }));
    expect(el.querySelector('app-error-state')).not.toBeNull();
  });
});
