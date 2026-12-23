import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { ExceptionResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { ClinicianDirectory, ClinicianOption } from './clinician-directory.service';
import {
  HoursRow,
  WEEK_ORDER,
  canDeleteException,
  canEditHours,
  normalizeTime,
  toRanges,
  toRows,
  validateRows,
} from './hours-rules';
import { SchedulingService } from './scheduling.service';
import { FALLBACK_TIME_ZONE, addDays, formatDayLong, todayInZone } from './scheduling-rules';

const EXCEPTION_WINDOW_DAYS = 365;

/** Weekly working hours and exceptions (blocks) of a clinician in the active unit. */
@Component({
  selector: 'app-expediente',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppEmptyState,
    AppErrorState,
    AppInnerHeader,
    AppSkeletonList,
  ],
  styleUrl: './expediente.page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content
        ><main class="app-page">
          <app-inner-header [title]="t('expediente.title')" [backLink]="'/app/agenda'" />

          @if (message(); as text) {
            <app-alert-banner [tone]="messageTone()" [title]="t(text)" />
          }

          @if (clinicians().length > 1) {
            <label class="select">
              <span>{{ t('expediente.clinician') }}</span>
              <select (change)="choose($any($event.target).value)">
                @for (c of clinicians(); track c.id) {
                  <option [value]="c.id" [selected]="c.id === clinicianId()">{{ c.name }}</option>
                }
              </select>
            </label>
          } @else if (clinicians().length === 1) {
            <p class="who">{{ clinicians()[0].name }}</p>
          }

          @if (!clinicianId()) {
            <app-empty-state icon="clock" [title]="t('expediente.noClinician')" />
          } @else if (failed()) {
            <app-error-state (retry)="load()" />
          } @else if (loading()) {
            <app-skeleton-list [rows]="4" />
          } @else {
            @if (!canEdit()) {
              <p class="readonly">{{ t('expediente.readOnly') }}</p>
            }

            <section class="block" aria-labelledby="hours-title">
              <h2 id="hours-title" class="block__title">{{ t('expediente.hours.title') }}</h2>
              @if (zone() !== null) {
                <p class="hint">{{ t('expediente.hours.zone', { zone: zone() }) }}</p>
              }
              <ul class="days">
                @for (day of weekOrder; track day) {
                  <li class="day">
                    <h3 class="day__name">{{ t('expediente.days.' + day) }}</h3>
                    <div class="day__body">
                      @for (row of rowsOf(day); track row.key) {
                        <div class="range" [class.range--bad]="issues().has(row.key)">
                          @if (canEdit()) {
                            <label>
                              <span class="sr-only">{{ t('expediente.hours.start') }}</span>
                              <input
                                type="time"
                                [value]="row.start"
                                (input)="edit(row.key, 'start', $any($event.target).value)"
                              />
                            </label>
                            <span aria-hidden="true">–</span>
                            <label>
                              <span class="sr-only">{{ t('expediente.hours.end') }}</span>
                              <input
                                type="time"
                                [value]="row.end"
                                (input)="edit(row.key, 'end', $any($event.target).value)"
                              />
                            </label>
                            <button
                              type="button"
                              class="link"
                              (click)="removeRow(row.key)"
                              [attr.aria-label]="
                                t('expediente.hours.removeRange', {
                                  day: t('expediente.days.' + day),
                                })
                              "
                            >
                              {{ t('expediente.hours.remove') }}
                            </button>
                          } @else {
                            <span class="range__text">{{ row.start }} – {{ row.end }}</span>
                          }
                          @if (issues().get(row.key); as issue) {
                            <p class="range__error" role="alert">
                              {{ t('expediente.hours.issue.' + issue) }}
                            </p>
                          }
                        </div>
                      } @empty {
                        <span class="muted">{{ t('expediente.hours.closed') }}</span>
                      }
                      @if (canEdit()) {
                        <button type="button" class="link" (click)="addRow(day)">
                          {{ t('expediente.hours.add') }}
                        </button>
                      }
                    </div>
                  </li>
                }
              </ul>
              @if (canEdit()) {
                <div class="actions">
                  <ion-button [disabled]="saving() || !dirty()" (click)="saveHours()">
                    {{ saving() ? t('expediente.saving') : t('common.save') }}
                  </ion-button>
                </div>
              }
            </section>

            <section class="block" aria-labelledby="exc-title">
              <h2 id="exc-title" class="block__title">{{ t('expediente.exceptions.title') }}</h2>

              @if (exceptionsFailed()) {
                <app-error-state (retry)="loadExceptions()" />
              } @else if (!exceptions().length) {
                <app-empty-state
                  icon="calendar"
                  [title]="t('expediente.exceptions.empty')"
                  [description]="t('expediente.exceptions.emptyHint')"
                />
              } @else {
                <ul class="exceptions">
                  @for (e of exceptions(); track e.id) {
                    <li class="exception">
                      <div class="exception__main">
                        <strong>{{ dayLabel(e.date) }}</strong>
                        <span>{{ periodOf(e, t('expediente.exceptions.wholeDay')) }}</span>
                        @if (e.clinicianId === null) {
                          <span class="tag">{{ t('expediente.exceptions.wholeUnit') }}</span>
                        }
                        @if (e.reason) {
                          <span class="muted">{{ e.reason }}</span>
                        }
                      </div>
                      @if (mayDelete(e)) {
                        <button
                          type="button"
                          class="link link--danger"
                          (click)="removeException(e)"
                        >
                          {{ t('expediente.exceptions.remove') }}
                        </button>
                      }
                    </li>
                  }
                </ul>
              }

              @if (canEdit() || canManageUnit()) {
                @if (creating()) {
                  <form class="form" (submit)="$event.preventDefault(); createException()">
                    <label class="field">
                      <span>{{ t('expediente.exceptions.date') }}</span>
                      <input
                        id="exc-date"
                        type="date"
                        [value]="draft().date"
                        [min]="today()"
                        (input)="patch({ date: $any($event.target).value })"
                      />
                    </label>
                    <label class="check">
                      <input
                        type="checkbox"
                        [checked]="draft().wholeDay"
                        (change)="patch({ wholeDay: $any($event.target).checked })"
                      />
                      <span>{{ t('expediente.exceptions.wholeDay') }}</span>
                    </label>
                    @if (!draft().wholeDay) {
                      <div class="times">
                        <label class="field">
                          <span>{{ t('expediente.hours.start') }}</span>
                          <input
                            type="time"
                            [value]="draft().start"
                            (input)="patch({ start: $any($event.target).value })"
                          />
                        </label>
                        <label class="field">
                          <span>{{ t('expediente.hours.end') }}</span>
                          <input
                            type="time"
                            [value]="draft().end"
                            (input)="patch({ end: $any($event.target).value })"
                          />
                        </label>
                      </div>
                    }
                    @if (canManageUnit()) {
                      <label class="check">
                        <input
                          type="checkbox"
                          [checked]="draft().wholeUnit"
                          (change)="patch({ wholeUnit: $any($event.target).checked })"
                        />
                        <span>{{ t('expediente.exceptions.wholeUnitOption') }}</span>
                      </label>
                    }
                    <label class="field">
                      <span>{{ t('expediente.exceptions.reason') }}</span>
                      <input
                        type="text"
                        maxlength="200"
                        [value]="draft().reason"
                        (input)="patch({ reason: $any($event.target).value })"
                      />
                    </label>
                    @if (draftIssue(); as issue) {
                      <p class="range__error" role="alert">
                        {{ t('expediente.exceptions.issue.' + issue) }}
                      </p>
                    }
                    <div class="actions">
                      <ion-button type="submit" [disabled]="saving() || !!draftIssue()">
                        {{ saving() ? t('expediente.saving') : t('expediente.exceptions.create') }}
                      </ion-button>
                      <ion-button fill="outline" (click)="creating.set(false)">
                        {{ t('common.cancel') }}
                      </ion-button>
                    </div>
                  </form>
                } @else {
                  <div class="actions">
                    <ion-button fill="outline" (click)="openCreate()">
                      {{ t('expediente.exceptions.new') }}
                    </ion-button>
                  </div>
                }
              }
            </section>
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class ExpedientePage {
  private readonly session = inject(SessionStore);
  private readonly scheduling = inject(SchedulingService);
  private readonly directory = inject(ClinicianDirectory);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly transloco = inject(TranslocoService);

  protected readonly weekOrder = WEEK_ORDER;
  protected readonly clinicians = signal<ClinicianOption[]>([]);
  protected readonly clinicianId = signal<string | null>(null);
  protected readonly zone = signal<string | null>(null);
  protected readonly rows = signal<HoursRow[]>([]);
  private readonly saved = signal('');
  protected readonly exceptions = signal<ExceptionResponse[]>([]);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  protected readonly exceptionsFailed = signal(false);
  protected readonly saving = signal(false);
  protected readonly creating = signal(false);
  protected readonly message = signal<string | null>(null);
  protected readonly messageTone = signal<'success' | 'critical'>('success');
  protected readonly draft = signal(emptyDraft(''));
  private nextKey = 1000;

  private readonly unitId = computed(() => this.session.activeUnit()?.id ?? null);
  private readonly userId = computed(() => this.session.context()?.user.id ?? null);
  protected readonly today = signal(todayInZone(FALLBACK_TIME_ZONE));

  protected readonly canEdit = computed(() =>
    canEditHours(this.session.permissions(), this.userId(), this.clinicianId()),
  );
  /** Admin may also block the whole unit. */
  protected readonly canManageUnit = computed(() =>
    this.session.hasPermission('scheduling.manage-hours'),
  );
  protected readonly issues = computed(() => validateRows(this.rows()));
  protected readonly dirty = computed(
    () => JSON.stringify(this.rows().map(strip)) !== this.saved(),
  );
  protected readonly draftIssue = computed(() => {
    const d = this.draft();
    if (!d.date) return 'date';
    if (!d.wholeDay && (!d.start || !d.end)) return 'time';
    if (!d.wholeDay && d.end <= d.start) return 'order';
    if (!d.wholeUnit && !this.clinicianId()) return 'clinician';
    return null;
  });

  constructor() {
    effect(() => {
      const unit = this.unitId();
      if (unit) untracked(() => void this.init(unit));
    });
  }

  protected rowsOf(day: number): HoursRow[] {
    return this.rows().filter((r) => r.day === day);
  }

  protected dayLabel(ymd: string): string {
    return formatDayLong(ymd);
  }

  protected periodOf(e: ExceptionResponse, wholeDay: string): string {
    return e.start && e.end ? `${normalizeTime(e.start)} – ${normalizeTime(e.end)}` : wholeDay;
  }

  protected mayDelete(e: ExceptionResponse): boolean {
    return canDeleteException(this.session.permissions(), this.userId(), e);
  }

  protected choose(id: string): void {
    this.clinicianId.set(id || null);
    this.message.set(null);
    this.creating.set(false);
    void this.load();
  }

  async load(): Promise<void> {
    const unit = this.unitId();
    const clinician = this.clinicianId();
    if (!unit || !clinician) {
      this.loading.set(false);
      return;
    }
    this.loading.set(true);
    this.failed.set(false);
    const [hours] = await Promise.all([
      this.scheduling.hours(unit, clinician),
      this.loadExceptions(),
    ]);
    if (hours.ok) {
      this.setRows(toRows(hours.data.ranges));
    } else {
      this.failed.set(true);
    }
    this.loading.set(false);
  }

  async loadExceptions(): Promise<void> {
    const unit = this.unitId();
    if (!unit) return;
    const from = this.today();
    const result = await this.scheduling.exceptions(
      unit,
      from,
      addDays(from, EXCEPTION_WINDOW_DAYS),
      this.clinicianId(),
    );
    this.exceptionsFailed.set(!result.ok);
    if (result.ok) this.exceptions.set(result.data);
  }

  protected edit(key: number, field: 'start' | 'end', value: string): void {
    this.rows.update((rows) => rows.map((r) => (r.key === key ? { ...r, [field]: value } : r)));
  }

  protected addRow(day: number): void {
    const last = this.rowsOf(day).at(-1);
    const start = last?.end && last.end < '18:00' ? last.end : '08:00';
    const end = start < '12:00' ? '12:00' : '18:00';
    this.rows.update((rows) => [...rows, { key: this.nextKey++, day, start, end }]);
  }

  protected removeRow(key: number): void {
    this.rows.update((rows) => rows.filter((r) => r.key !== key));
  }

  protected async saveHours(): Promise<void> {
    const unit = this.unitId();
    const clinician = this.clinicianId();
    if (!unit || !clinician || this.saving()) return;
    if (this.issues().size) {
      this.report(false, 'expediente.hours.invalid');
      return;
    }
    this.saving.set(true);
    const result = await this.scheduling.saveHours(unit, clinician, toRanges(this.rows()));
    this.saving.set(false);
    if (result.ok) this.setRows(toRows(result.data.ranges));
    this.report(
      result.ok,
      result.ok
        ? 'expediente.hours.saved'
        : result.status === 403
          ? 'expediente.forbidden'
          : 'expediente.hours.saveFailed',
    );
  }

  protected openCreate(): void {
    this.draft.set(emptyDraft(this.today(), !this.clinicianId()));
    this.creating.set(true);
  }

  protected patch(change: Partial<ReturnType<typeof emptyDraft>>): void {
    this.draft.update((d) => ({ ...d, ...change }));
  }

  protected async createException(): Promise<void> {
    const unit = this.unitId();
    const d = this.draft();
    if (!unit || this.saving() || this.draftIssue()) return;
    this.saving.set(true);
    const result = await this.scheduling.createException({
      unitId: unit,
      clinicianId: d.wholeUnit ? null : this.clinicianId(),
      date: d.date,
      start: d.wholeDay ? null : d.start,
      end: d.wholeDay ? null : d.end,
      reason: d.reason.trim() || null,
    });
    this.saving.set(false);
    if (result.ok) {
      this.creating.set(false);
      await this.loadExceptions();
    }
    this.report(
      result.ok,
      result.ok
        ? 'expediente.exceptions.created'
        : result.status === 403
          ? 'expediente.forbidden'
          : 'expediente.exceptions.createFailed',
    );
  }

  protected async removeException(e: ExceptionResponse): Promise<void> {
    const confirmed = await this.confirmDialog.confirm({
      title: this.transloco.translate('expediente.exceptions.removeTitle', {
        date: formatDayLong(e.date),
      }),
      consequence: this.transloco.translate('expediente.exceptions.removeMessage'),
      confirmLabel: this.transloco.translate('expediente.exceptions.remove'),
      cancelLabel: this.transloco.translate('common.cancel'),
    });
    if (!confirmed) return;
    const result = await this.scheduling.deleteException(e.id);
    if (result.ok) await this.loadExceptions();
    this.report(
      result.ok,
      result.ok
        ? 'expediente.exceptions.removed'
        : result.status === 403
          ? 'expediente.forbidden'
          : 'expediente.exceptions.removeFailed',
    );
  }

  private async init(unit: string): Promise<void> {
    this.loading.set(true);
    const zone = await this.scheduling.timeZoneOf(unit);
    this.zone.set(zone);
    this.today.set(todayInZone(zone));
    const user = this.session.context()?.user;
    let list = await this.directory.list(unit);
    const seesUnit =
      this.session.hasPermission('scheduling.manage-hours') ||
      this.session.hasPermission('scheduling.write-unit');
    if (!seesUnit && user) {
      // A clinician manages only the own hours.
      list = [list.find((c) => c.id === user.id) ?? { id: user.id, name: user.name }];
    }
    this.clinicians.set(list);
    const current = this.clinicianId();
    this.clinicianId.set(list.find((c) => c.id === current)?.id ?? list[0]?.id ?? null);
    await this.load();
  }

  private setRows(rows: HoursRow[]): void {
    this.rows.set(rows);
    this.saved.set(JSON.stringify(rows.map(strip)));
  }

  private report(ok: boolean, key: string): void {
    this.messageTone.set(ok ? 'success' : 'critical');
    this.message.set(key);
  }
}

const strip = (r: HoursRow) => [r.day, r.start, r.end];

function emptyDraft(date: string, wholeUnit = false) {
  return { date, wholeDay: true, start: '08:00', end: '12:00', wholeUnit, reason: '' };
}
