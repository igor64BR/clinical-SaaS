import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type {
  ChargeResponse,
  PaymentResponse,
  RefundRequest,
  RegisterPaymentRequest,
} from '../../api/generated/types.gen';
import { RefundForm, RegisterPaymentForm } from './payment-forms.component';

/** Picks the form shown inside the modal (sheet at 360, dialog at 1280). */
@Component({
  selector: 'app-payments-write-forms',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RegisterPaymentForm, RefundForm],
  template: `
    @if (mode() === 'register') {
      <app-register-payment-form
        [balanceCents]="num(charge().balanceCents)"
        [busy]="busy()"
        [error]="error()"
        (submitted)="register.emit($event)"
        (cancelled)="closed.emit()"
      />
    } @else if (mode() === 'refund' && payment(); as p) {
      <app-refund-form
        [refundableCents]="num(p.refundableCents)"
        [method]="p.method"
        [busy]="busy()"
        [error]="error()"
        (submitted)="refund.emit($event)"
        (cancelled)="closed.emit()"
      />
    }
  `,
})
export class PaymentsWriteForms {
  readonly mode = input<'register' | 'refund' | null>(null);
  readonly charge = input.required<ChargeResponse>();
  readonly payment = input<PaymentResponse | null>(null);
  readonly busy = input(false);
  readonly error = input('');
  readonly register = output<RegisterPaymentRequest>();
  readonly refund = output<RefundRequest>();
  readonly closed = output<void>();
  protected readonly num = Number;
}
