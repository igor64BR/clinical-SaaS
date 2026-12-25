import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  linkedSignal,
  output,
  signal,
  untracked,
} from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective } from '@jsverse/transloco';
import type { RefundRequest, RegisterPaymentRequest } from '../../api/generated/types.gen';
import { AppSegmented } from '../../ui/segmented/segmented.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import {
  PAYMENT_METHODS,
  centsToMasked,
  formatBrl,
  maskBrl,
  methodKey,
  parseBrlCents,
} from './payments-rules';

const FORM_STYLES = `
  .form {
    display: grid;
    gap: var(--app-space-4);
    padding: var(--app-space-4);
  }
  h2,
  p {
    margin: 0;
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: var(--app-space-2);
  }
`;

function mask(event: Event): string {
  const input = event.target as HTMLInputElement;
  input.value = maskBrl(input.value);
  return input.value;
}

/** Register payment form. Typed data stays when the server answers 422 (`error` shows at the amount). */
@Component({
  selector: 'app-register-payment-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonButton, AppSegmented, AppTextField],
  styles: FORM_STYLES,
  template: `
    <form *transloco="let t" class="form" novalidate (submit)="$event.preventDefault(); submit()">
      <h2>{{ t('payments.register.title') }}</h2>
      <app-segmented
        [ariaLabel]="t('payments.register.method')"
        [options]="options(t)"
        [(value)]="method"
      />
      <app-text-field
        [label]="t('payments.register.amount')"
        [error]="amountError() ? t(amountError()) : ''"
      >
        <input
          name="amount"
          inputmode="numeric"
          autocomplete="off"
          [value]="shown()"
          (input)="edit($event)"
        />
      </app-text-field>
      <app-text-field [label]="t('payments.register.receipt')">
        <input
          name="receipt"
          maxlength="80"
          [value]="receipt()"
          (input)="receipt.set(text($event))"
        />
      </app-text-field>
      <app-text-field [label]="t('payments.register.note')">
        <textarea
          name="note"
          rows="2"
          maxlength="300"
          [value]="note()"
          (input)="note.set(text($event))"
        ></textarea>
      </app-text-field>
      <div class="actions">
        <ion-button type="submit" [disabled]="busy()">{{
          t('payments.register.submit')
        }}</ion-button>
        <ion-button type="button" fill="outline" (click)="cancelled.emit()">{{
          t('common.cancel')
        }}</ion-button>
      </div>
    </form>
  `,
})
export class RegisterPaymentForm {
  readonly balanceCents = input.required<number>();
  readonly busy = input(false);
  /** i18n key of a server error for the amount field. */
  readonly error = input('');
  readonly submitted = output<RegisterPaymentRequest>();
  readonly cancelled = output<void>();

  protected readonly method = signal(PAYMENT_METHODS[0]);
  protected readonly amount = signal<string | null>(null);
  protected readonly receipt = signal('');
  protected readonly note = signal('');
  protected readonly invalid = signal(false);
  protected readonly edited = signal(false);
  protected readonly shown = computed(() => this.amount() ?? centsToMasked(this.balanceCents()));
  protected readonly amountError = computed(() =>
    this.invalid() && parseBrlCents(this.shown()) <= 0
      ? 'payments.errors.amountRequired'
      : this.serverError(),
  );
  protected readonly serverError = computed(() => (this.edited() ? '' : this.error()));

  constructor() {
    // A new server answer is about the amount as it is now.
    effect(() => {
      this.error();
      untracked(() => this.edited.set(false));
    });
  }

  /** Typing a new amount makes the previous server error stale. */
  protected edit(event: Event): void {
    this.amount.set(mask(event));
    this.edited.set(true);
  }

  protected options(t: (key: string) => string) {
    return PAYMENT_METHODS.map((value) => ({ value, label: t(methodKey(value)) }));
  }

  protected text(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  protected submit(): void {
    const cents = parseBrlCents(this.shown());
    if (cents <= 0) {
      this.invalid.set(true);
      return;
    }
    this.invalid.set(false);
    this.edited.set(false);
    this.submitted.emit({
      method: this.method(),
      amountCents: cents,
      receiptReference: this.receipt().trim() || null,
      note: this.note().trim() || null,
    });
  }
}

/** Refund form + confirmation step. Reason is required: confirm stays disabled while empty. */
@Component({
  selector: 'app-refund-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonButton, AppTextField],
  styles: FORM_STYLES,
  template: `
    <form *transloco="let t" class="form" novalidate (submit)="$event.preventDefault(); next()">
      @if (!confirming()) {
        <h2>{{ t('payments.refund.title') }}</h2>
        <app-text-field
          [label]="t('payments.refund.amount')"
          [error]="amountError() ? t(amountError()) : ''"
        >
          <input
            name="amount"
            inputmode="numeric"
            autocomplete="off"
            [value]="shown()"
            (input)="edit($event)"
          />
        </app-text-field>
        <app-text-field
          [label]="t('payments.refund.reason')"
          [required]="true"
          [error]="reasonMissing() && touched() ? t('payments.errors.reasonRequired') : ''"
        >
          <textarea
            name="reason"
            rows="2"
            maxlength="300"
            [value]="reason()"
            (input)="reason.set(text($event))"
            (blur)="touched.set(true)"
          ></textarea>
        </app-text-field>
        <div class="actions">
          <ion-button type="submit" color="danger" [disabled]="reasonMissing() || busy()">{{
            t('payments.refund.submit')
          }}</ion-button>
          <ion-button type="button" fill="outline" (click)="cancelled.emit()">{{
            t('common.cancel')
          }}</ion-button>
        </div>
      } @else {
        <h2>{{ t('payments.refund.confirmTitle') }}</h2>
        <p>
          {{
            t('payments.refund.confirmText', {
              amount: amountLabel(),
              method: t(methodKey(method())),
            })
          }}
        </p>
        <div class="actions">
          <ion-button type="button" color="danger" [disabled]="busy()" (click)="confirm()">{{
            t('payments.refund.confirm')
          }}</ion-button>
          <ion-button type="button" fill="outline" (click)="confirming.set(false)">{{
            t('payments.refund.back')
          }}</ion-button>
        </div>
      }
    </form>
  `,
})
export class RefundForm {
  readonly refundableCents = input.required<number>();
  readonly method = input.required<string>();
  /** Pre-filled reason (editable), e.g. when refunding a pending cancellation. */
  readonly initialReason = input('');
  readonly busy = input(false);
  readonly error = input('');
  readonly submitted = output<RefundRequest>();
  readonly cancelled = output<void>();

  protected readonly amount = signal<string | null>(null);
  protected readonly reason = linkedSignal(() => this.initialReason());
  protected readonly touched = signal(false);
  protected readonly edited = signal(false);
  protected readonly confirming = signal(false);
  protected readonly shown = computed(() => this.amount() ?? centsToMasked(this.refundableCents()));
  protected readonly cents = computed(() => parseBrlCents(this.shown()));
  protected readonly reasonMissing = computed(() => !this.reason().trim());
  protected readonly amountError = computed(() =>
    this.cents() <= 0 ? 'payments.errors.amountRequired' : this.serverError(),
  );
  protected readonly serverError = computed(() => (this.edited() ? '' : this.error()));

  constructor() {
    // A new server answer is about the amount as it is now.
    effect(() => {
      this.error();
      untracked(() => this.edited.set(false));
    });
  }
  protected readonly amountLabel = computed(() => formatBrl(this.cents()));
  protected readonly methodKey = methodKey;

  protected text(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  /** Typing a new amount makes the previous server error stale. */
  protected edit(event: Event): void {
    this.amount.set(mask(event));
    this.edited.set(true);
  }

  protected next(): void {
    if (this.reasonMissing()) {
      this.touched.set(true);
      return;
    }
    if (this.cents() > 0) this.confirming.set(true);
  }

  protected confirm(): void {
    if (this.reasonMissing() || this.cents() <= 0) return;
    this.edited.set(false);
    this.submitted.emit({ amountCents: this.cents(), reason: this.reason().trim() });
    this.confirming.set(false);
  }
}
