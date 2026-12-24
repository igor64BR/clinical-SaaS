import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ToastController } from '@ionic/angular/toast-controller';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { SessionStore } from '../../core/session/session.store';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { charge } from '../../../testing/msw/payments';
import { translocoTesting } from '../../i18n/testing';
import { PaymentPanel } from './payment-panel.component';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

@Component({ imports: [PaymentPanel], template: `<app-payment-panel appointmentId="a-1" />` })
class Host {}

async function render(permissions: string[], response = charge(), status = 200) {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  const calls: string[] = [];
  server.use(
    http.get(`${API}/api/payments/*`, ({ request }) => {
      calls.push(request.url);
      return HttpResponse.json(response, { status });
    }),
  );
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      { provide: ToastController, useValue: {} },
      {
        provide: SessionStore,
        useValue: { hasPermission: (p: string) => permissions.includes(p) },
      },
    ],
  });
  const fixture = TestBed.createComponent(Host);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return { el: fixture.nativeElement as HTMLElement, calls, fixture };
}

describe('PaymentPanel', () => {
  it('clinician without payments.read: no panel and no call to the payments API', async () => {
    const { el, calls, fixture } = await render(['scheduling.read', 'medical-records.read']);
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();
    expect(el.querySelector('.panel')).toBeNull();
    expect(calls).toEqual([]);
  });

  it('front desk sees status Pendente and the balance', async () => {
    const { el, calls, fixture } = await render(['payments.read']);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.textContent).toContain('Pendente');
    });
    expect(el.textContent).toContain('R$ 200,00');
    expect(calls).toHaveLength(1);
    expect(el.textContent).not.toContain('Registrar pagamento');
  });

  it('writer sees Registrar pagamento and Estornar with partial payment listed', async () => {
    const { el, fixture } = await render(
      ['payments.read', 'payments.write'],
      charge({
        status: 'partially_paid',
        paidCents: 5000,
        balanceCents: 15000,
        payments: [
          {
            id: 'p-1',
            method: 'cash',
            amountCents: 5000,
            refundedCents: 0,
            refundableCents: 5000,
            note: null,
            receiptReference: 'R-9',
            recordedAt: '2026-12-22T12:00:00Z',
            recordedBy: 'u-1',
            recordedByName: 'Bia',
            refunds: [],
          },
        ],
      }),
    );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.textContent).toContain('Parcial');
    });
    const text = el.textContent!;
    expect(text).toContain('Registrar pagamento');
    expect(text).toContain('Estornar');
    expect(text).toContain('Dinheiro');
    expect(text).toContain('R$ 150,00');
  });

  it('shows an error state with retry when the charge fails to load', async () => {
    const { el, fixture } = await render(['payments.read'], charge(), 500);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.querySelector('[role="alert"]')).not.toBeNull();
    });
    expect(el.textContent).toContain('Tentar de novo');
  });
});
