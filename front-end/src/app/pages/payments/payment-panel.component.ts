import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { IonModal } from '@ionic/angular/ion-modal';
import { ToastController } from '@ionic/angular/toast-controller';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { ChargeResponse, PaymentResponse } from '../../api/generated/types.gen';
import { Viewport } from '../../core/navigation/viewport';
import { SessionStore } from '../../core/session/session.store';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { Outcome } from '../patients/patients.service';
import { formatDateTime } from '../medical-records/medical-records-rules';
import { PaymentsService } from './payments.service';
import { PaymentsWriteForms } from './payments-write-forms.component';
import { formatBrl, methodKey, statusKey, statusTone } from './payments-rules';

/** Payment panel of the appointment detail. Without `payments.read` it renders nothing and calls nothing. */
@Component({
  selector: 'app-payment-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonButton,
    IonModal,
    AppErrorState,
    AppSkeletonList,
    AppStatusBadge,
    PaymentsWriteForms,
  ],
  styles: `
    ion-modal:not(.modal-sheet) {
      --height: auto;
      --max-height: 90%;
    }
    .panel {
      display: grid;
      gap: var(--app-space-3);
      margin-top: var(--app-space-5);
    }
    h2,
    p {
      margin: 0;
    }
    .head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
    }
    .sums {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(96px, 1fr));
      gap: var(--app-space-3);
      margin: 0;
    }
    .sums dt {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
    }
    .sums dd {
      margin: 0;
      font-weight: 600;
      font-variant-numeric: tabular-nums;
    }
    ul {
      display: grid;
      gap: var(--app-space-2);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: grid;
      gap: var(--app-space-1);
      padding: var(--app-space-3);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
    }
    .muted {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
    }
  `,
  template: `
    @if (canRead()) {
      <section *transloco="let t" class="panel" [attr.aria-label]="t('payments.title')">
        <div class="head">
          <h2>{{ t('payments.title') }}</h2>
          @if (charge(); as c) {
            <app-status-badge [tone]="tone()" [label]="t(statusLabel())" />
          }
        </div>
        @if (failed()) {
          <app-error-state [description]="t('payments.loadFailed')" (retry)="load()" />
        } @else if (charge(); as c) {
          <dl class="sums">
            <div>
              <dt>{{ t('payments.amount') }}</dt>
              <dd>{{ money(c.amountCents) }}</dd>
            </div>
            <div>
              <dt>{{ t('payments.paid') }}</dt>
              <dd>{{ money(c.paidCents) }}</dd>
            </div>
            @if (num(c.refundedCents) > 0) {
              <div>
                <dt>{{ t('payments.refunded') }}</dt>
                <dd>{{ money(c.refundedCents) }}</dd>
              </div>
            }
            <div>
              <dt>{{ t('payments.balance') }}</dt>
              <dd>{{ money(c.balanceCents) }}</dd>
            </div>
          </dl>
          @if (canWrite() && num(c.balanceCents) > 0) {
            <ion-button (click)="openRegister()">{{ t('payments.register.open') }}</ion-button>
          }
          @if (!c.payments.length) {
            <p class="muted">{{ t('payments.none') }}</p>
          } @else {
            <ul [attr.aria-label]="t('payments.list')">
              @for (p of c.payments; track p.id) {
                <li>
                  <div class="row">
                    <strong>{{ t(methodKey(p.method)) }} · {{ money(p.amountCents) }}</strong>
                    @if (canWrite() && num(p.refundableCents) > 0) {
                      <ion-button size="small" fill="outline" (click)="openRefund(p)">{{
                        t('payments.refund.open')
                      }}</ion-button>
                    }
                  </div>
                  <span class="muted"
                    >{{ when(p.recordedAt) }}
                    @if (p.recordedByName) {
                      · {{ t('payments.by', { name: p.recordedByName }) }}
                    }
                    @if (p.receiptReference) {
                      · {{ t('payments.receipt', { value: p.receiptReference }) }}
                    }
                  </span>
                  @if (p.note) {
                    <span class="muted">{{ p.note }}</span>
                  }
                  @for (r of p.refunds; track r.id) {
                    <span class="muted"
                      >{{ t('payments.refund.open') }} {{ money(r.amountCents) }} ·
                      {{ when(r.refundedAt) }} ·
                      {{ t('payments.refundOf', { reason: r.reason }) }}</span
                    >
                  }
                </li>
              }
            </ul>
          }
        } @else {
          <app-skeleton-list [rows]="3" />
        }

        <ion-modal
          [isOpen]="!!form()"
          [initialBreakpoint]="narrow() ? 1 : undefined"
          [breakpoints]="narrow() ? [0, 1] : undefined"
          (didDismiss)="closeForm()"
        >
          <ng-template>
            @if (charge(); as c) {
              <app-payments-write-forms
                [mode]="form()"
                [charge]="c"
                [payment]="selected()"
                [busy]="busy()"
                [error]="error()"
                (register)="register($event)"
                (refund)="refund($event)"
                (closed)="closeForm()"
              />
            }
          </ng-template>
        </ion-modal>
      </section>
    }
  `,
})
export class PaymentPanel implements OnInit {
  readonly appointmentId = input.required<string>();

  private readonly payments = inject(PaymentsService);
  private readonly session = inject(SessionStore);
  private readonly toasts = inject(ToastController);
  private readonly transloco = inject(TranslocoService);
  private readonly viewport = inject(Viewport);

  protected readonly canRead = computed(() => this.session.hasPermission('payments.read'));
  protected readonly canWrite = computed(() => this.session.hasPermission('payments.write'));
  protected readonly narrow = computed(() => !this.viewport.desktop());
  protected readonly charge = signal<ChargeResponse | null>(null);
  protected readonly failed = signal(false);
  protected readonly form = signal<'register' | 'refund' | null>(null);
  protected readonly selected = signal<PaymentResponse | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly tone = computed(() => statusTone(this.charge()?.status ?? ''));
  protected readonly statusLabel = computed(() => statusKey(this.charge()?.status ?? ''));
  protected readonly methodKey = methodKey;
  protected readonly money = formatBrl;
  protected readonly num = Number;

  ngOnInit(): Promise<void> {
    return this.load();
  }

  protected async load(): Promise<void> {
    if (!this.canRead()) return;
    this.failed.set(false);
    const result = await this.payments.charge(this.appointmentId());
    if (result.ok) this.charge.set(result.data);
    else this.failed.set(true);
  }

  protected when(iso: string): string {
    return formatDateTime(iso);
  }

  protected openRegister(): void {
    this.error.set('');
    this.form.set('register');
  }

  protected openRefund(payment: PaymentResponse): void {
    this.error.set('');
    this.selected.set(payment);
    this.form.set('refund');
  }

  protected closeForm(): void {
    this.form.set(null);
  }

  protected register(body: Parameters<PaymentsService['register']>[1]): Promise<void> {
    return this.save(() => this.payments.register(this.appointmentId(), body), 'register');
  }

  protected refund(body: Parameters<PaymentsService['refund']>[1]): Promise<void> {
    return this.save(() => this.payments.refund(this.selected()!.id, body), 'refund');
  }

  private async save(
    call: () => Promise<Outcome<ChargeResponse>>,
    kind: 'register' | 'refund',
  ): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    const result = await call();
    this.busy.set(false);
    if (result.ok) {
      this.charge.set(result.data);
      this.form.set(null);
      await this.toast(`payments.${kind}.done`);
      return;
    }
    this.error.set(errorKey(result, kind));
  }

  private async toast(key: string): Promise<void> {
    const toast = await this.toasts.create({
      message: this.transloco.translate(key),
      duration: 2500,
      position: 'bottom',
    });
    await toast.present();
  }
}

/** Maps a 422 to a pt-BR message by the field the server named; anything else is generic. */
export function errorKey(
  result: Extract<Outcome<unknown>, { ok: false }>,
  kind: 'register' | 'refund',
): string {
  if (result.status === 422) {
    if (result.errors['amountCents']) {
      return kind === 'register' ? 'payments.errors.exceedsBalance' : 'payments.errors.exceedsPaid';
    }
    if (result.errors['appointment']) return 'payments.errors.notPayable';
    if (result.errors['reason']) return 'payments.errors.reasonRequired';
  }
  return 'payments.errors.generic';
}
