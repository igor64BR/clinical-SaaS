import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { ToastController } from '@ionic/angular/toast-controller';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type {
  PendingRefundPaymentResponse,
  PendingRefundResponse,
  PendingRefundsResponse,
  RefundRequest,
} from '../../api/generated/types.gen';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { RefundForm } from './payment-forms.component';
import { errorKey } from './payment-panel.component';
import { PaymentsService } from './payments.service';
import { formatBrl, methodKey } from './payments-rules';

interface Selection {
  item: PendingRefundResponse;
  payment: PendingRefundPaymentResponse;
}

/**
 * Money held for appointments the clinic cancelled: a counter on the ledger that opens the list,
 * and a manual refund pre-filled from each pending payment. No automatic refund.
 */
@Component({
  selector: 'app-pending-refunds',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonButton, AppAlertBanner, RefundForm],
  styles: `
    :host {
      display: block;
    }
    .list {
      display: grid;
      gap: var(--app-space-3);
      margin: var(--app-space-3) 0 0;
      padding: 0;
      list-style: none;
    }
    @media (min-width: 768px) {
      .list {
        grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
      }
    }
    .card {
      display: grid;
      gap: var(--app-space-2);
      padding: var(--app-space-3);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .card h3 {
      margin: 0;
      font-size: var(--app-font-body);
    }
    .meta {
      margin: 0;
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
    }
    .due {
      margin: 0;
      font-weight: 600;
      font-variant-numeric: tabular-nums;
    }
    .payment {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
    }
  `,
  template: `
    @if (count() > 0) {
      <section *transloco="let t" [attr.aria-label]="t('payments.pending.title')">
        <app-alert-banner
          tone="warning"
          [title]="
            t(count() === 1 ? 'payments.pending.countOne' : 'payments.pending.countMany', {
              count: count(),
            })
          "
          [body]="t('payments.pending.hint')"
        >
          <ion-button size="small" fill="outline" (click)="toggle()">{{
            t(open() ? 'payments.pending.hide' : 'payments.pending.show')
          }}</ion-button>
        </app-alert-banner>
        @if (open()) {
          @if (failed()) {
            <app-alert-banner tone="critical" [title]="t('payments.loadFailed')" />
          }
          @if (data(); as d) {
            <ul class="list">
              @for (item of d.items; track item.chargeId) {
                <li class="card">
                  <h3>{{ item.patientName }}</h3>
                  <p class="meta">{{ item.serviceName }}</p>
                  <p class="due">
                    {{ t('payments.pending.due', { amount: money(item.dueCents) }) }}
                  </p>
                  @for (p of item.payments; track p.paymentId) {
                    @if (selected()?.payment?.paymentId === p.paymentId) {
                      <app-refund-form
                        [refundableCents]="num(p.refundableCents)"
                        [method]="p.method"
                        [initialReason]="t('payments.pending.reason')"
                        [busy]="busy()"
                        [error]="error() ? t(error()) : ''"
                        (submitted)="refund($event)"
                        (cancelled)="selected.set(null)"
                      />
                    } @else {
                      <div class="payment">
                        <span>{{ t(methodKey(p.method)) }} · {{ money(p.refundableCents) }}</span>
                        @if (canWrite()) {
                          <ion-button size="small" fill="outline" (click)="choose(item, p)">{{
                            t('payments.refund.open')
                          }}</ion-button>
                        }
                      </div>
                    }
                  }
                </li>
              }
            </ul>
          }
        }
      </section>
    }
  `,
})
export class PendingRefunds {
  readonly unitId = input.required<string | null>();

  private readonly payments = inject(PaymentsService);
  private readonly session = inject(SessionStore);
  private readonly toasts = inject(ToastController);
  private readonly transloco = inject(TranslocoService);

  protected readonly canWrite = computed(() => this.session.hasPermission('payments.write'));
  protected readonly count = signal(0);
  protected readonly open = signal(false);
  protected readonly data = signal<PendingRefundsResponse | null>(null);
  protected readonly failed = signal(false);
  protected readonly selected = signal<Selection | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly money = formatBrl;
  protected readonly methodKey = methodKey;
  protected readonly num = Number;

  constructor() {
    effect(() => {
      const unit = this.unitId();
      untracked(() => {
        this.open.set(false);
        this.data.set(null);
        this.selected.set(null);
        void this.refresh(unit);
      });
    });
    const realtime = inject(RealtimeService);
    const subs = [
      realtime.refundDue$.subscribe((e) => {
        if (e.unitId === this.unitId()) void this.refresh(e.unitId);
      }),
      realtime.connected$.subscribe(() => void this.refresh(this.unitId())),
    ];
    inject(DestroyRef).onDestroy(() => subs.forEach((s) => s.unsubscribe()));
  }

  protected toggle(): void {
    this.open.update((v) => !v);
    if (this.open()) void this.loadList();
  }

  protected choose(item: PendingRefundResponse, payment: PendingRefundPaymentResponse): void {
    this.error.set('');
    this.selected.set({ item, payment });
  }

  protected async refund(body: RefundRequest): Promise<void> {
    const sel = this.selected();
    if (!sel) return;
    this.busy.set(true);
    this.error.set('');
    const result = await this.payments.refund(sel.payment.paymentId, body);
    this.busy.set(false);
    if (!result.ok) {
      this.error.set(errorKey(result, 'refund'));
      return;
    }
    this.selected.set(null);
    const toast = await this.toasts.create({
      message: this.transloco.translate('payments.refund.done'),
      duration: 2500,
      position: 'bottom',
    });
    await toast.present();
    await this.refresh(this.unitId());
  }

  private async refresh(unit: string | null): Promise<void> {
    if (!unit || !this.session.hasPermission('payments.read')) {
      this.count.set(0);
      return;
    }
    const result = await this.payments.pendingRefundCount(unit);
    if (unit !== this.unitId()) return;
    if (result.ok) this.count.set(Number(result.data.count));
    if (this.open()) await this.loadList();
  }

  private async loadList(): Promise<void> {
    const unit = this.unitId();
    if (!unit) return;
    this.failed.set(false);
    const result = await this.payments.pendingRefunds(unit);
    if (unit !== this.unitId()) return;
    if (result.ok) {
      this.data.set(result.data);
      this.count.set(Number(result.data.count));
      if (!result.data.items.length) this.open.set(false);
    } else {
      this.failed.set(true);
    }
  }
}
