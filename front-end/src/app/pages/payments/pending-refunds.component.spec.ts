import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { Subject } from 'rxjs';
import { client } from '../../api/generated/client.gen';
import { RealtimeService, RefundDueEvent } from '../../core/realtime/realtime.service';
import { SessionStore } from '../../core/session/session.store';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { translocoTesting } from '../../i18n/testing';
import { PendingRefunds } from './pending-refunds.component';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const pendingItem = {
  chargeId: 'c-1',
  appointmentId: 'a-1',
  patientId: 'pt-1',
  patientName: 'Ana Lima',
  serviceName: 'Limpeza',
  dueCents: 5000,
  payments: [{ paymentId: 'p-1', method: 'pix', refundableCents: 5000 }],
};

async function render(write = true) {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  const state = { items: [pendingItem] as unknown[], refunds: [] as unknown[], countCalls: 0 };
  server.use(
    http.get(`${API}/api/payments/refunds/pending/count`, () => {
      state.countCalls++;
      return HttpResponse.json({ count: state.items.length });
    }),
    http.get(`${API}/api/payments/refunds/pending`, () =>
      HttpResponse.json({ count: state.items.length, totalDueCents: 5000, items: state.items }),
    ),
    http.post(`${API}/api/payments/payments/p-1/refunds`, async ({ request }) => {
      state.refunds.push(await request.json());
      state.items = [];
      return HttpResponse.json({});
    }),
  );
  const refundDue$ = new Subject<RefundDueEvent>();
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      {
        provide: SessionStore,
        useValue: {
          hasPermission: (p: string) => p === 'payments.read' || (write && p === 'payments.write'),
        },
      },
      { provide: RealtimeService, useValue: { refundDue$, connected$: new Subject() } },
    ],
  });
  const fixture = TestBed.createComponent(PendingRefunds);
  const unitId = signal<string | null>('unit-1');
  fixture.componentRef.setInput('unitId', unitId());
  fixture.detectChanges();
  const el = fixture.nativeElement as HTMLElement;
  const settle = async (check: () => void) =>
    vi.waitFor(() => {
      fixture.detectChanges();
      check();
    });
  await settle(() => expect(el.textContent).toContain('1 estorno pendente'));
  return { fixture, el, state, refundDue$, settle };
}

const button = (el: HTMLElement, text: string) =>
  [...el.querySelectorAll('ion-button')].find((b) => b.textContent?.includes(text)) as HTMLElement;

describe('PendingRefunds', () => {
  it('shows the counter and opens the list in cards', async () => {
    const { el, settle } = await render();
    button(el, 'Ver pendentes').click();
    await settle(() => expect(el.querySelector('.card')!.textContent).toContain('Ana Lima'));
    expect(el.querySelector('.card')!.textContent).toContain('R$ 50,00');
  });

  it('refunds pre-filled from the pending item and the counter goes away', async () => {
    const { el, state, settle } = await render();
    button(el, 'Ver pendentes').click();
    await settle(() => expect(button(el, 'Estornar')).toBeTruthy());
    button(el, 'Estornar').click();
    await settle(() => expect(el.querySelector('textarea')).toBeTruthy());
    expect((el.querySelector('textarea') as HTMLTextAreaElement).value).toBe(
      'Consulta cancelada pela clínica',
    );
    expect((el.querySelector('input[name=amount]') as HTMLInputElement).value).toContain('50,00');
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    await settle(() => expect(button(el, 'Confirmar estorno')).toBeTruthy());
    button(el, 'Confirmar estorno').click();
    await settle(() => expect(el.textContent).not.toContain('estorno pendente'));
    expect(state.refunds).toEqual([
      { amountCents: 5000, reason: 'Consulta cancelada pela clínica' },
    ]);
  });

  it('hides the refund action without payments.write', async () => {
    const { el, settle } = await render(false);
    button(el, 'Ver pendentes').click();
    await settle(() => expect(el.querySelector('.card')).toBeTruthy());
    expect(button(el, 'Estornar')).toBeUndefined();
  });

  it('refreshes the counter on refundDue for the unit', async () => {
    const { state, refundDue$ } = await render();
    const before = state.countCalls;
    refundDue$.next({ unitId: 'other', appointmentId: 'a-2', amountCents: 100 });
    refundDue$.next({ unitId: 'unit-1', appointmentId: 'a-2', amountCents: 100 });
    await vi.waitFor(() => expect(state.countCalls).toBe(before + 1));
  });
});
