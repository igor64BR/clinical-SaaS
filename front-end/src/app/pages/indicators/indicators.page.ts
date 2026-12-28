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
import { NgTemplateOutlet } from '@angular/common';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonModal } from '@ionic/angular/ion-modal';
import { TranslocoDirective } from '@jsverse/transloco';
import type { IndicatorsResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import {
  AppDataTable,
  DataTableColumn,
  DataTableState,
} from '../../ui/data-table/data-table.component';
import { AppDateTimePicker } from '../../ui/date-time-picker/date-time-picker.component';
import { pickerLabels } from '../../ui/date-time-picker/picker-labels';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppField } from '../../ui/field/field.component';
import { AppSegmented } from '../../ui/segmented/segmented.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { ClinicianDirectory, ClinicianOption } from '../agenda/clinician-directory.service';
import { SchedulingService } from '../agenda/scheduling.service';
import { IndicatorsService } from './indicators.service';
import {
  IndicatorFilters,
  MetricDef,
  PERIODS,
  Variation,
  formatMetric,
  formatVariation,
  isCustomRangeValid,
  periodQuery,
  variationOf,
  visibleMetrics,
} from './indicators-rules';

type View = 'chart' | 'table';
type Status = 'loading' | 'ready' | 'error' | 'forbidden';

const DEFAULT_FILTERS: IndicatorFilters = {
  period: 'month',
  from: '',
  to: '',
  clinicianUserId: '',
  serviceId: '',
};
const WIDE_QUERY = '(min-width: 992px)';

interface MetricRow {
  readonly def: MetricDef;
  readonly current: string | null;
  readonly previous: string | null;
  readonly variation: Variation;
  readonly currentRaw: number;
  readonly previousRaw: number;
}

/** Indicators of the active unit: cards, bar chart + equivalent table, filters (sheet on 360). */
@Component({
  selector: 'app-indicators-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    NgTemplateOutlet,
    IonContent,
    IonButton,
    IonModal,
    TranslocoDirective,
    AppAlertBanner,
    AppDataTable,
    AppDateTimePicker,
    AppEmptyState,
    AppErrorState,
    AppField,
    AppSegmented,
    AppSkeletonList,
  ],
  styles: `
    .app-page {
      display: grid;
      gap: var(--app-space-4);
    }
    h1 {
      margin: 0;
    }
    .bar,
    .filters {
      display: flex;
      flex-wrap: wrap;
      align-items: end;
      gap: var(--app-space-3);
    }
    .filters app-field {
      min-width: 160px;
    }
    .native {
      width: 100%;
      min-height: 44px;
      padding: 0 var(--app-space-3);
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
      background: var(--app-color-surface, transparent);
      color: inherit;
      font: inherit;
    }
    .sheet {
      display: grid;
      gap: var(--app-space-4);
      padding: var(--app-space-4);
    }
    .sheet .filters {
      flex-direction: column;
      align-items: stretch;
    }
    .sheet app-field {
      display: block;
    }
    .sheet h2 {
      margin: 0;
    }
    .actions {
      display: flex;
      gap: var(--app-space-2);
      justify-content: flex-end;
    }
    .filters .actions {
      margin-left: auto;
      align-items: end;
    }
    .filters .actions ion-button {
      --padding-top: 0;
      --padding-bottom: 0;

      height: var(--app-control-height);
      min-height: var(--app-control-height);
      margin: 0;
    }
    .filters .native {
      min-height: var(--app-control-height);
    }
    .range {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    .cards {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: var(--app-space-3);
      margin: 0;
    }
    .card {
      container-type: inline-size;
      padding: var(--app-space-3);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      color: var(--app-color-text);
      box-shadow: var(--app-shadow-floating);
      display: grid;
      gap: var(--app-space-1);
    }
    .card dt {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
    }
    .card dd {
      margin: 0;
    }
    .value {
      /* Scales with the card so R$ 9.999.999,99 fits one line at 360 px (2 columns). */
      font-size: clamp(0.875rem, 10.5cqi, 1.5rem);
      white-space: nowrap;
      font-weight: 600;
      font-variant-numeric: tabular-nums;
    }
    .variation {
      font-size: var(--app-font-label);
      font-variant-numeric: tabular-nums;
    }
    .variation--up {
      color: var(--app-color-success, inherit);
    }
    .variation--down {
      color: var(--app-color-danger, inherit);
    }
    .charts {
      display: grid;
      gap: var(--app-space-4);
    }
    .chart {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .chart__label {
      font-size: var(--app-font-label);
    }
    .chart__row {
      display: grid;
      grid-template-columns: 1fr auto;
      align-items: center;
      gap: var(--app-space-2);
    }
    .chart__track {
      height: 10px;
      border-radius: 5px;
      background: var(--app-color-border);
    }
    .chart__bar {
      display: block;
      height: 100%;
      min-width: 2px;
      border-radius: 5px;
      background: var(--app-color-primary, currentColor);
    }
    .chart__bar--previous {
      opacity: 0.45;
    }
    .chart__num {
      font-variant-numeric: tabular-nums;
      font-size: var(--app-font-label);
      text-align: right;
      min-width: 3.5rem;
    }
    .legend {
      margin: 0;
      font-size: var(--app-font-label);
      color: var(--app-color-text-muted);
    }
    @media (min-width: 992px) {
      .cards {
        grid-template-columns: repeat(4, minmax(0, 1fr));
      }
      .charts {
        grid-template-columns: 1fr 1fr;
        align-items: start;
      }
    }
  `,
  template: `
    <ng-template #filterActions let-t="t">
      <div class="actions">
        <ion-button fill="outline" (click)="clear()">{{
          t('indicators.filters.clear')
        }}</ion-button>
        <ion-button [disabled]="draftInvalid()" (click)="apply()">{{
          t('indicators.filters.apply')
        }}</ion-button>
      </div>
    </ng-template>

    <ng-template #filterForm let-t="t" let-inline="inline">
      <div class="filters">
        <app-field [label]="t('indicators.filters.period')">
          <select
            class="native"
            [value]="draft().period"
            (change)="patch({ period: $any($event.target).value })"
          >
            @for (p of periods; track p) {
              <option [value]="p" [selected]="p === draft().period">
                {{ t('indicators.period.' + p) }}
              </option>
            }
          </select>
        </app-field>
        @if (draft().period === 'custom') {
          <app-date-time-picker
            dateOnly
            [labels]="labels(t)"
            [placeholder]="t('indicators.filters.datePlaceholder')"
            [ariaLabel]="t('indicators.filters.from')"
            [doneLabel]="t('common.done')"
            [date]="draft().from"
            (dateChange)="patch({ from: $event ?? '' })"
          />
          <app-date-time-picker
            dateOnly
            [labels]="labels(t)"
            [placeholder]="t('indicators.filters.datePlaceholder')"
            [ariaLabel]="t('indicators.filters.to')"
            [doneLabel]="t('common.done')"
            [date]="draft().to"
            (dateChange)="patch({ to: $event ?? '' })"
          />
        }
        <app-field [label]="t('indicators.filters.clinician')">
          <select class="native" (change)="patch({ clinicianUserId: $any($event.target).value })">
            <option value="" [selected]="!draft().clinicianUserId">
              {{ t('indicators.filters.allClinicians') }}
            </option>
            @for (c of clinicians(); track c.id) {
              <option [value]="c.id" [selected]="c.id === draft().clinicianUserId">
                {{ c.name }}
              </option>
            }
          </select>
        </app-field>
        <app-field [label]="t('indicators.filters.service')">
          <select class="native" (change)="patch({ serviceId: $any($event.target).value })">
            <option value="" [selected]="!draft().serviceId">
              {{ t('indicators.filters.allServices') }}
            </option>
            @for (s of services(); track s.id) {
              <option [value]="s.id" [selected]="s.id === draft().serviceId">{{ s.name }}</option>
            }
          </select>
        </app-field>
        @if (inline) {
          <ng-container *ngTemplateOutlet="filterActions; context: { t: t }" />
        }
      </div>
      @if (draftInvalid()) {
        <app-alert-banner tone="warning" [title]="t('indicators.filters.invalidRange')" />
      }
      @if (saveFailed()) {
        <app-alert-banner tone="warning" [title]="t('indicators.filters.saveFailed')" />
      }
    </ng-template>

    <ion-content *transloco="let t">
      <main class="app-page">
        <h1 class="app-page__title">{{ t('indicators.title') }}</h1>

        @if (wide()) {
          <section [attr.aria-label]="t('indicators.filters.title')">
            <ng-container *ngTemplateOutlet="filterForm; context: { t: t, inline: true }" />
          </section>
        } @else {
          <div class="bar">
            <ion-button fill="outline" (click)="sheetOpen.set(true)">
              {{ t('indicators.filters.open') }}
              @if (activeCount() > 0) {
                ({{ activeCount() }})
              }
            </ion-button>
          </div>
          <ion-modal
            [isOpen]="sheetOpen()"
            [initialBreakpoint]="0.9"
            [breakpoints]="[0, 0.9]"
            (didDismiss)="sheetOpen.set(false)"
          >
            <ng-template>
              <section class="sheet" [attr.aria-label]="t('indicators.filters.title')">
                <h2>{{ t('indicators.filters.title') }}</h2>
                <ng-container *ngTemplateOutlet="filterForm; context: { t: t }" />
                <ng-container *ngTemplateOutlet="filterActions; context: { t: t }" />
              </section>
            </ng-template>
          </ion-modal>
        }

        @switch (status()) {
          @case ('loading') {
            <app-skeleton-list [rows]="6" />
          }
          @case ('forbidden') {
            <app-empty-state
              icon="shield-check"
              [title]="t('indicators.forbidden.title')"
              [description]="t('indicators.forbidden.description')"
            />
          }
          @case ('error') {
            <app-error-state
              [title]="t('indicators.error.title')"
              [description]="t('indicators.error.description')"
              (retry)="reload()"
            />
          }
          @default {
            @if (data(); as d) {
              <p class="range">{{ rangeText() }} · {{ t('indicators.vsPrevious') }}</p>

              @if (d.current.suppressed) {
                <app-alert-banner
                  tone="info"
                  [title]="t('indicators.suppressed.title')"
                  [body]="t('indicators.suppressed.description')"
                />
              }

              <dl class="cards" [attr.aria-label]="t('indicators.cards')">
                @for (r of rows(); track r.def.key) {
                  <div class="card">
                    <dt>{{ t('indicators.metric.' + r.def.key) }}</dt>
                    <dd class="value">{{ r.current ?? t('indicators.suppressed.short') }}</dd>
                    @if (!d.current.suppressed) {
                      <dd class="variation" [class]="'variation variation--' + r.variation.kind">
                        @switch (r.variation.kind) {
                          @case ('up') {
                            <span aria-hidden="true">▲</span>
                          }
                          @case ('down') {
                            <span aria-hidden="true">▼</span>
                          }
                        }
                        {{ variationText(r.variation, t) }}
                        <span class="sr-only">{{ t('indicators.vsPrevious') }}</span>
                      </dd>
                    }
                  </div>
                }
              </dl>

              @if (!d.current.suppressed) {
                @if (!wide()) {
                  <app-segmented
                    [ariaLabel]="t('indicators.view.label')"
                    [options]="views(t)"
                    [value]="view()"
                    (valueChange)="view.set($any($event))"
                  />
                }
                <div class="charts">
                  @if (wide() || view() === 'chart') {
                    <section>
                      <h2>{{ t('indicators.chart.title') }}</h2>
                      <p class="legend">{{ t('indicators.chart.legend') }}</p>
                      <ul class="chart" aria-hidden="true">
                        @for (r of chartRows(); track r.def.key) {
                          <li>
                            <span class="chart__label">{{
                              t('indicators.metric.' + r.def.key)
                            }}</span>
                            <div class="chart__row">
                              <span class="chart__track"
                                ><span
                                  class="chart__bar"
                                  [style.width.%]="width(r, 'current')"
                                ></span
                              ></span>
                              <span class="chart__num">{{ r.current }}</span>
                            </div>
                            <div class="chart__row">
                              <span class="chart__track"
                                ><span
                                  class="chart__bar chart__bar--previous"
                                  [style.width.%]="width(r, 'previous')"
                                ></span
                              ></span>
                              <span class="chart__num">{{ r.previous }}</span>
                            </div>
                          </li>
                        }
                      </ul>
                    </section>
                  }
                  @if (wide() || view() === 'table') {
                    <section>
                      <h2>{{ t('indicators.table.title') }}</h2>
                      <app-data-table
                        [columns]="columns(t)"
                        [rows]="rows()"
                        [rowKey]="rowKey"
                        [interactive]="false"
                        [state]="tableState()"
                        [caption]="t('indicators.table.caption')"
                        [emptyTitle]="t('indicators.table.empty')"
                      />
                    </section>
                  }
                </div>
              }
            }
          }
        }
      </main>
    </ion-content>
  `,
})
export class IndicatorsPage implements OnInit {
  private readonly service = inject(IndicatorsService);
  private readonly session = inject(SessionStore);
  private readonly directory = inject(ClinicianDirectory);
  private readonly scheduling = inject(SchedulingService);

  protected readonly periods = PERIODS;
  protected readonly labels = pickerLabels;
  protected readonly rowKey = (row: MetricRow): string => row.def.key;

  protected readonly draft = signal<IndicatorFilters>({ ...DEFAULT_FILTERS });
  private readonly applied = signal<IndicatorFilters>({ ...DEFAULT_FILTERS });
  protected readonly data = signal<IndicatorsResponse | null>(null);
  protected readonly status = signal<Status>('loading');
  protected readonly view = signal<View>('chart');
  protected readonly sheetOpen = signal(false);
  protected readonly saveFailed = signal(false);
  protected readonly clinicians = signal<ClinicianOption[]>([]);
  protected readonly services = signal<{ id: string; name: string }[]>([]);
  private readonly mq = typeof matchMedia === 'function' ? matchMedia(WIDE_QUERY) : null;
  protected readonly wide = signal(this.mq?.matches ?? false);
  private ready = false;

  protected readonly unitId = computed(() => this.session.activeUnit()?.id ?? null);
  protected readonly draftInvalid = computed(() => {
    const d = this.draft();
    return d.period === 'custom' && !isCustomRangeValid(d.from, d.to);
  });
  protected readonly activeCount = computed(() => {
    const a = this.applied();
    return [a.period !== DEFAULT_FILTERS.period, a.clinicianUserId, a.serviceId].filter(Boolean)
      .length;
  });
  protected readonly rows = computed<MetricRow[]>(() => {
    const d = this.data();
    if (!d) return [];
    return visibleMetrics(d).map((def) => ({
      def,
      current: formatMetric(def, d.current[def.key]),
      previous: formatMetric(def, d.previous[def.key]),
      variation: variationOf(d.current[def.key], d.previous[def.key]),
      currentRaw: Number(d.current[def.key] ?? 0),
      previousRaw: Number(d.previous[def.key] ?? 0),
    }));
  });
  protected readonly chartRows = computed(() => this.rows().filter((r) => r.def.chart));
  protected readonly tableState = computed<DataTableState>(() =>
    this.rows().length ? 'ready' : 'empty',
  );
  protected readonly rangeText = computed(() => {
    const c = this.data()?.current;
    return c ? `${shortDate(c.from)} - ${shortDate(c.to)}` : '';
  });

  constructor() {
    this.mq?.addEventListener?.('change', (e) => this.wide.set(e.matches));
    // Another unit selected: same filters, new data.
    effect(() => {
      this.unitId();
      untracked(() => {
        if (this.ready) void this.fetch();
      });
    });
  }

  async ngOnInit(): Promise<void> {
    void this.loadOptions();
    const prefs = await this.service.preferences();
    if (prefs.ok) {
      const p = prefs.data;
      const filters: IndicatorFilters = {
        period: p.period || DEFAULT_FILTERS.period,
        from: p.from?.slice(0, 10) ?? '',
        to: p.to?.slice(0, 10) ?? '',
        clinicianUserId: p.clinicianUserId ?? '',
        serviceId: p.serviceId ?? '',
      };
      this.draft.set(filters);
      this.applied.set(filters);
    } else if (prefs.status === 403) {
      this.status.set('forbidden');
      return;
    }
    this.ready = true;
    await this.fetch();
  }

  protected patch(change: Partial<IndicatorFilters>): void {
    this.draft.update((d) => ({ ...d, ...change }));
  }

  protected clear(): void {
    this.draft.set({ ...DEFAULT_FILTERS });
  }

  protected async apply(): Promise<void> {
    if (this.draftInvalid()) return;
    this.applied.set(this.draft());
    this.sheetOpen.set(false);
    this.saveFailed.set(false);
    const [, saved] = await Promise.all([this.fetch(), this.service.savePreferences(this.draft())]);
    if (!saved.ok) this.saveFailed.set(true);
  }

  protected reload(): void {
    void this.fetch();
  }

  protected views(t: (key: string) => string) {
    return [
      { value: 'chart', label: t('indicators.view.chart') },
      { value: 'table', label: t('indicators.view.table') },
    ];
  }

  protected variationText(v: Variation, t: (key: string) => string): string {
    if (v.kind === 'new') return t('indicators.variation.new');
    if (v.kind === 'none') return t('indicators.variation.none');
    return formatVariation(v);
  }

  protected width(r: MetricRow, which: 'current' | 'previous'): number {
    const max = Math.max(r.currentRaw, r.previousRaw);
    if (max <= 0) return 0;
    return Math.round(((which === 'current' ? r.currentRaw : r.previousRaw) / max) * 100);
  }

  protected columns(t: (key: string) => string): DataTableColumn<MetricRow>[] {
    return [
      {
        key: 'def',
        header: t('indicators.table.metric'),
        primary: true,
        render: (r) => t(`indicators.metric.${r.def.key}`),
      },
      {
        key: 'current',
        header: t('indicators.table.current'),
        meta: true,
        metaLabeled: true,
        render: (r) => r.current ?? '',
      },
      {
        key: 'previous',
        header: t('indicators.table.previous'),
        meta: true,
        metaLabeled: true,
        render: (r) => r.previous ?? '',
      },
      {
        key: 'variation',
        header: t('indicators.table.variation'),
        meta: true,
        render: (r) => this.variationText(r.variation, t),
      },
    ];
  }

  private async loadOptions(): Promise<void> {
    const unit = this.unitId();
    if (unit) this.clinicians.set(await this.directory.list(unit));
    const services = await this.scheduling.services();
    if (services.ok) this.services.set(services.data.map(({ id, name }) => ({ id, name })));
  }

  private fetchSeq = 0;

  private async fetch(): Promise<void> {
    const seq = ++this.fetchSeq;
    this.status.set('loading');
    const result = await this.service.indicators(periodQuery(this.applied()));
    if (seq !== this.fetchSeq) return;
    if (result.ok) {
      this.data.set(result.data);
      this.status.set('ready');
    } else {
      this.status.set(result.status === 403 ? 'forbidden' : 'error');
    }
  }
}

function shortDate(value: string): string {
  const [y, m, d] = value.slice(0, 10).split('-');
  return y && m && d ? `${d}/${m}/${y}` : value;
}
