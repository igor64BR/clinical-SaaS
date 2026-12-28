import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { LedgerItemResponse, LedgerResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import {
  AppDataTable,
  DataTableColumn,
  DataTableState,
} from '../../ui/data-table/data-table.component';
import { AppDateTimePicker } from '../../ui/date-time-picker/date-time-picker.component';
import { pickerLabels } from '../../ui/date-time-picker/picker-labels';
import { AppSegmented } from '../../ui/segmented/segmented.component';
import { SchedulingService } from '../agenda/scheduling.service';
import { FALLBACK_TIME_ZONE, todayInZone } from '../agenda/scheduling-rules';
import { formatDateTime } from '../medical-records/medical-records-rules';
import { PendingRefunds } from './pending-refunds.component';
import { LEDGER_PAGE_SIZE, PaymentsService } from './payments.service';
import { PeriodPreset, formatBrl, methodKey, presetDays, windowOf } from './payments-rules';

/** Unit ledger: totals per method and paginated entries. Shows no clinical data. */
@Component({
  selector: 'app-ledger-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    IonContent,
    IonButton,
    TranslocoDirective,
    AppAlertBanner,
    AppDataTable,
    AppDateTimePicker,
    AppSegmented,
    PendingRefunds,
  ],
  styles: `
    .app-page {
      display: grid;
      gap: var(--app-space-4);
    }
    h1 {
      margin: 0;
    }
    .custom {
      display: flex;
      flex-wrap: wrap;
      align-items: end;
      gap: var(--app-space-3);
    }
    .totals {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
      gap: var(--app-space-3);
      margin: 0;
    }
    .totals div {
      padding: var(--app-space-3);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .totals dt {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
    }
    .totals dd {
      margin: 0;
      font-weight: 600;
      font-variant-numeric: tabular-nums;
    }
    .pager {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
    }
  `,
  template: `
    <ion-content *transloco="let t">
      <main class="app-page">
        <h1 class="app-page__title">{{ t('payments.financeTitle') }}</h1>
        <app-pending-refunds [unitId]="unitId()" />
        <app-segmented
          [ariaLabel]="t('payments.period.label')"
          [options]="presets(t)"
          [value]="preset()"
          (valueChange)="choose($event)"
        />
        @if (preset() === 'custom') {
          <div class="custom">
            <app-date-time-picker
              dateOnly
              [labels]="labels(t)"
              [placeholder]="t('payments.period.datePlaceholder')"
              [ariaLabel]="t('payments.period.from')"
              [doneLabel]="t('common.done')"
              [date]="from()"
              (dateChange)="from.set($event ?? '')"
            />
            <app-date-time-picker
              dateOnly
              [labels]="labels(t)"
              [placeholder]="t('payments.period.datePlaceholder')"
              [ariaLabel]="t('payments.period.to')"
              [doneLabel]="t('common.done')"
              [date]="to()"
              (dateChange)="to.set($event ?? '')"
            />
            <ion-button (click)="applyCustom()">{{ t('payments.period.apply') }}</ion-button>
          </div>
        }
        @if (warning(); as key) {
          <app-alert-banner tone="warning" [title]="t(key)" />
        }

        @if (data(); as d) {
          <dl class="totals" [attr.aria-label]="t('payments.ledger.totals')">
            @for (m of d.totalsByMethod; track m.method) {
              <div>
                <dt>{{ t(methodKey(m.method)) }}</dt>
                <dd>{{ money(net(m)) }}</dd>
              </div>
            }
          </dl>
        }

        <app-data-table
          [columns]="columns(t)"
          [rows]="rows()"
          [rowKey]="rowKey"
          [state]="state()"
          [caption]="t('payments.ledger.caption')"
          [emptyTitle]="t('payments.ledger.empty')"
          [emptyDescription]="t('payments.ledger.emptyHint')"
          (rowActivate)="open($event)"
          (retry)="reload()"
        />

        @if (pages() > 1) {
          <nav class="pager" [attr.aria-label]="t('payments.ledger.list')">
            <ion-button fill="outline" [disabled]="page() <= 1" (click)="go(-1)">{{
              t('payments.ledger.prev')
            }}</ion-button>
            <span>{{ t('payments.ledger.page', { page: page(), pages: pages() }) }}</span>
            <ion-button fill="outline" [disabled]="page() >= pages()" (click)="go(1)">{{
              t('payments.ledger.next')
            }}</ion-button>
          </nav>
        }
      </main>
    </ion-content>
  `,
})
export class LedgerPage implements OnInit {
  private readonly payments = inject(PaymentsService);
  private readonly scheduling = inject(SchedulingService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);

  protected readonly preset = signal<PeriodPreset>('today');
  protected readonly from = signal('');
  protected readonly to = signal('');
  protected readonly warning = signal('');
  protected readonly data = signal<LedgerResponse | null>(null);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  protected readonly page = signal(1);
  protected readonly rows = computed(() => this.data()?.items ?? []);
  protected readonly pages = computed(() =>
    Math.max(1, Math.ceil(Number(this.data()?.totalItems ?? 0) / LEDGER_PAGE_SIZE)),
  );
  protected readonly state = computed<DataTableState>(() =>
    this.loading() ? 'loading' : this.failed() ? 'error' : this.rows().length ? 'ready' : 'empty',
  );
  protected readonly unitId = computed(() => this.session.activeUnit()?.id ?? null);
  private zone = FALLBACK_TIME_ZONE;
  private period: { from: string; to: string } | null = null;

  protected readonly money = formatBrl;
  protected readonly methodKey = methodKey;
  protected readonly labels = pickerLabels;
  protected readonly rowKey = (row: LedgerItemResponse): string => `${row.kind}-${row.id}`;

  constructor() {
    // Another unit selected: same period, new data.
    effect(() => {
      this.unitId();
      untracked(() => {
        if (this.period) void this.fetch(1);
      });
    });
  }

  async ngOnInit(): Promise<void> {
    const unit = this.unitId();
    if (unit) this.zone = await this.scheduling.timeZoneOf(unit);
    this.choose('today');
  }

  protected presets(t: (key: string) => string) {
    return (['today', 'yesterday', 'week', 'custom'] as const).map((value) => ({
      value,
      label: t(`payments.period.${value}`),
    }));
  }

  protected columns(
    t: (key: string, params?: object) => string,
  ): DataTableColumn<LedgerItemResponse>[] {
    return [
      { key: 'patientName', header: t('payments.ledger.patient'), primary: true },
      { key: 'serviceName', header: t('payments.ledger.service'), meta: true },
      {
        key: 'method',
        header: t('payments.ledger.method'),
        meta: true,
        render: (r) => t(methodKey(r.method)),
      },
      {
        key: 'occurredAt',
        header: t('payments.ledger.when'),
        meta: true,
        render: (r) => formatDateTime(r.occurredAt, this.zone),
      },
      {
        key: 'kind',
        header: t('payments.ledger.kind'),
        badge: (r) => ({
          tone: r.kind === 'refund' ? 'warning' : 'success',
          label: t(r.kind === 'refund' ? 'payments.ledger.refund' : 'payments.ledger.payment'),
        }),
      },
      {
        key: 'amountCents',
        header: t('payments.ledger.value'),
        kind: 'money',
        render: (r) => formatBrl(r.amountCents),
      },
    ];
  }

  protected net(m: { paidCents: number | string; refundedCents: number | string }): number {
    return Number(m.paidCents) - Number(m.refundedCents);
  }

  protected choose(value: string): void {
    const preset = value as PeriodPreset;
    this.preset.set(preset);
    this.warning.set('');
    if (preset === 'custom') return;
    const [first, last] = presetDays(preset, todayInZone(this.zone));
    this.run(first, last);
  }

  protected applyCustom(): void {
    this.run(this.from(), this.to());
  }

  protected reload(): void {
    void this.fetch(this.page());
  }

  protected go(step: number): void {
    void this.fetch(this.page() + step);
  }

  protected open(row: LedgerItemResponse): void {
    void this.router.navigate(['/app/agenda', row.appointmentId]);
  }

  private run(first: string, last: string): void {
    const window = windowOf(first, last, this.zone);
    if (typeof window === 'string') {
      this.warning.set(
        window === 'tooLong' ? 'payments.period.tooLong' : 'payments.period.invalid',
      );
      return;
    }
    this.warning.set('');
    this.period = window;
    void this.fetch(1);
  }

  private async fetch(page: number): Promise<void> {
    const unit = this.unitId();
    if (!this.period || !unit) return;
    this.loading.set(true);
    this.failed.set(false);
    const result = await this.payments.ledger(unit, this.period.from, this.period.to, page);
    this.loading.set(false);
    if (result.ok) {
      this.data.set(result.data);
      this.page.set(page);
    } else {
      this.failed.set(true);
    }
  }
}
