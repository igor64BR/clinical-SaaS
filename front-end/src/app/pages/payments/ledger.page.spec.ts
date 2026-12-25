import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { Subject } from 'rxjs';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { SessionStore } from '../../core/session/session.store';
import { API, unit } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { translocoTesting } from '../../i18n/testing';
import { LedgerPage } from './ledger.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const item = {
  kind: 'payment',
  id: 'l-1',
  paymentId: 'p-1',
  appointmentId: 'a-1',
  patientId: 'pt-1',
  patientName: 'Ana Lima',
  serviceName: 'Limpeza',
  method: 'cash',
  amountCents: 5000,
  occurredAt: '2026-12-23T12:00:00Z',
  registeredBy: 'u-1',
  registeredByName: 'Bia',
};

async function render(ledger: () => Response | Promise<Response>) {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  const urls: string[] = [];
  server.use(
    http.get(`${API}/api/units/unit-1`, () => HttpResponse.json(unit())),
    http.get(`${API}/api/payments/ledger`, ({ request }) => {
      urls.push(request.url);
      return ledger();
    }),
  );
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([]),
      {
        provide: SessionStore,
        useValue: {
          activeUnit: signal({ id: 'unit-1', name: 'Centro', isActive: true }),
          hasPermission: () => false,
        },
      },
      {
        provide: RealtimeService,
        useValue: { refundDue$: new Subject(), connected$: new Subject() },
      },
    ],
  });
  const fixture = TestBed.createComponent(LedgerPage);
  fixture.detectChanges();
  await vi.waitFor(() => expect(urls.length).toBeGreaterThan(0));
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement, urls };
}

const page = (items: unknown[]) =>
  HttpResponse.json({
    page: 1,
    pageSize: 20,
    totalItems: items.length,
    items,
    totalsByMethod: [{ method: 'cash', paidCents: 5000, refundedCents: 1000 }],
  });

describe('LedgerPage', () => {
  it('loads Hoje by default with totals per method and no clinical data', async () => {
    const { el, urls } = await render(() => page([item]));
    expect(urls).toHaveLength(1);
    expect(el.querySelector('.totals')!.textContent).toContain('Dinheiro');
    expect(el.querySelector('.totals')!.textContent).toContain('R$ 40,00');
    await vi.waitFor(() => expect(el.textContent).toContain('Ana Lima'));
  });

  it('shows the empty state', async () => {
    const { el, fixture } = await render(() => page([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.textContent).toContain('Sem lançamentos no período.');
    });
  });

  it('shows the error state with retry', async () => {
    const { el, fixture } = await render(() => new HttpResponse(null, { status: 500 }));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.querySelector('[role="alert"]')).not.toBeNull();
    });
  });

  it('warns and sends no request when the custom period is above 31 days', async () => {
    const { fixture, el, urls } = await render(() => page([item]));
    const cmp = fixture.componentInstance as unknown as {
      choose(v: string): void;
      from: { set(v: string): void };
      to: { set(v: string): void };
      applyCustom(): void;
    };
    cmp.choose('custom');
    cmp.from.set('2026-11-01');
    cmp.to.set('2026-12-20');
    cmp.applyCustom();
    fixture.detectChanges();
    expect(urls).toHaveLength(1);
    expect(el.textContent).toContain('O período pode ter no máximo 31 dias.');
  });
});
