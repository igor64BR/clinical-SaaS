import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { debounceTime, filter } from 'rxjs';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonCheckbox } from '@ionic/angular/ion-checkbox';
import { IonContent } from '@ionic/angular/ion-content';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { IonPopover } from '@ionic/angular/ion-popover';
import { IonSelect } from '@ionic/angular/ion-select';
import { IonSelectOption } from '@ionic/angular/ion-select-option';
import { TranslocoDirective } from '@jsverse/transloco';
import type { AppointmentResponse } from '../../api/generated/types.gen';
import { Viewport } from '../../core/navigation/viewport';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { SessionStore } from '../../core/session/session.store';
import { AppField } from '../../ui/field/field.component';
import { AppSegmented } from '../../ui/segmented/segmented.component';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { ClinicianDirectory, ClinicianOption } from './clinician-directory.service';
import { SchedulingService } from './scheduling.service';
import {
  CalendarView,
  FALLBACK_TIME_ZONE,
  VIEWS,
  daysBetween,
  formatDayLong,
  formatDayShort,
  formatMonth,
  isNow,
  formatWeekday,
  groupByDay,
  isCancelled,
  monthCells,
  parseYmd,
  patientName,
  statusKey,
  statusTone,
  stepDate,
  timeInZone,
  todayInZone,
  windowFor,
} from './scheduling-rules';

const REALTIME_DEBOUNCE_MS = 500;

/** Day / week / month calendar of the active unit. State lives in the URL (d, v, c). */
@Component({
  selector: 'app-agenda',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    IonContent,
    IonCheckbox,
    IonItem,
    IonLabel,
    IonList,
    IonPopover,
    IonSelect,
    IonSelectOption,
    AppField,
    AppSegmented,
    NgTemplateOutlet,
    RouterLink,
    TranslocoDirective,
    IonButton,
    HasPermissionDirective,
    AppEmptyState,
    AppErrorState,
    AppIcon,
    AppSkeletonList,
    AppStatusBadge,
  ],
  styleUrls: ['./agenda.page.scss', './agenda-month.styles.scss'],
  template: `
    <ng-container *transloco="let t">
      <ion-content
        ><main class="app-page">
          <header class="app-page__head">
            <h1 class="app-page__title">{{ title(t) }}</h1>
            <div class="app-page__actions">
              @if (viewport.desktop()) {
                <ion-button fill="outline" routerLink="/app/agenda/expediente">
                  <app-icon slot="start" name="clock" />
                  {{ t('agenda.hours') }}
                </ion-button>
              }
              <ion-button
                *hasPermission="'scheduling.write'"
                class="new"
                [routerLink]="'/app/agenda/nova'"
                [queryParams]="newParams()"
              >
                <app-icon slot="start" name="plus" />
                {{ t('agenda.new') }}
              </ion-button>
              <ion-button
                id="agenda-more"
                fill="clear"
                class="more"
                [attr.aria-label]="t('agenda.more')"
              >
                <app-icon slot="icon-only" name="ellipsis" [size]="24" />
              </ion-button>
              <ion-popover #more trigger="agenda-more" triggerAction="click">
                <ng-template>
                  <ion-list lines="none" class="more-menu">
                    @if (!viewport.desktop()) {
                      <ion-item
                        button
                        [detail]="false"
                        routerLink="/app/agenda/expediente"
                        (click)="more.dismiss()"
                      >
                        <app-icon slot="start" name="clock" />
                        <ion-label>{{ t('agenda.hours') }}</ion-label>
                      </ion-item>
                    }
                    <ion-item>
                      <ion-checkbox
                        labelPlacement="end"
                        justify="start"
                        [checked]="showCancelled()"
                        (ionChange)="setCancelled($event.detail.checked)"
                        >{{ t('agenda.showCancelled') }}</ion-checkbox
                      >
                    </ion-item>
                  </ion-list>
                </ng-template>
              </ion-popover>
            </div>
          </header>

          <div class="toolbar">
            <div class="nav" role="group" [attr.aria-label]="t('agenda.navigate')">
              <button
                type="button"
                class="icon-btn"
                (click)="step(-1)"
                [attr.aria-label]="t('agenda.previous')"
              >
                <app-icon name="chevron-left" />
              </button>
              <button type="button" class="today" (click)="today()">{{ t('agenda.today') }}</button>
              <button
                type="button"
                class="icon-btn"
                (click)="step(1)"
                [attr.aria-label]="t('agenda.next')"
              >
                <app-icon name="chevron-right" />
              </button>
            </div>
            <app-segmented
              class="views"
              [options]="viewOptions(t)"
              [value]="view()"
              (valueChange)="go({ v: $event })"
              [ariaLabel]="t('agenda.viewLabel')"
            />
          </div>

          @if (showPeriod()) {
            <p class="period" aria-live="polite">{{ periodLabel() }}</p>
          }

          @if (!mine && clinicians().length) {
            <div class="filters">
              <app-field [label]="t('agenda.clinician')">
                <ion-select
                  interface="popover"
                  [value]="clinicianId() ?? ''"
                  (ionChange)="go({ c: $event.detail.value || null })"
                >
                  <ion-select-option value="">{{ t('agenda.allClinicians') }}</ion-select-option>
                  @for (c of clinicians(); track c.id) {
                    <ion-select-option [value]="c.id">{{ c.name }}</ion-select-option>
                  }
                </ion-select>
              </app-field>
            </div>
          }

          @if (realtime.longOffline()) {
            <p class="zone-note" role="status">{{ t('agenda.realtimePaused') }}</p>
          }

          @if (zoneDiffers()) {
            <p class="zone-note">{{ t('agenda.zoneNote', { zone: zone() }) }}</p>
          }

          @if (failed()) {
            <app-error-state (retry)="load()" />
          } @else if (loading()) {
            <app-skeleton-list [rows]="4" />
          } @else if (view() === 'mes') {
            <div class="month" role="grid" [attr.aria-label]="periodLabel()">
              @for (n of weekdayHeads; track n) {
                <span class="month__head" role="columnheader">{{ n }}</span>
              }
              @for (cell of cells(); track $index) {
                @if (cell) {
                  <a
                    class="month__day"
                    [class.month__day--today]="cell === todayYmd()"
                    role="gridcell"
                    routerLink="/app/agenda"
                    [queryParams]="{ d: cell, v: 'dia' }"
                    queryParamsHandling="merge"
                    [attr.aria-label]="dayAria(cell, t)"
                  >
                    <span>{{ cell.slice(8) }}</span>
                    @if (count(cell); as n) {
                      <span class="dot">{{ n }}</span>
                    }
                  </a>
                } @else {
                  <span role="gridcell"></span>
                }
              }
            </div>
          } @else if (view() === 'dia') {
            @if (!visible().length) {
              <app-empty-state
                icon="calendar"
                [title]="t('agenda.emptyDay')"
                [actionLabel]="canWrite() ? t('agenda.new') : ''"
                (action)="newAppointment()"
              />
            } @else {
              <ul class="list">
                @for (a of visible(); track a.id) {
                  <ng-container *ngTemplateOutlet="item; context: { $implicit: a }" />
                }
              </ul>
            }
          } @else {
            <div class="week">
              @for (day of weekDays(); track day) {
                <section
                  class="week__day"
                  [class.week__day--empty]="!itemsOf(day).length"
                  [attr.aria-label]="dayLong(day)"
                >
                  <h2 class="week__title" [class.week__title--today]="day === todayYmd()">
                    <span class="week__wd">{{ weekday(day) }}</span> {{ day.slice(8) }}
                  </h2>
                  @if (itemsOf(day).length) {
                    <ul class="list">
                      @for (a of itemsOf(day); track a.id) {
                        <ng-container *ngTemplateOutlet="item; context: { $implicit: a }" />
                      }
                    </ul>
                  } @else {
                    <p class="week__none">{{ t('agenda.emptyShort') }}</p>
                  }
                </section>
              }
            </div>
            @if (!visible().length) {
              <p class="week__all-empty">{{ t('agenda.emptyWeek') }}</p>
            }
          }

          <ng-template #item let-a>
            <li
              class="item"
              [class.item--cancelled]="cancelled(a)"
              [class.item--now]="isCurrent(a)"
            >
              <a
                class="item__link"
                [routerLink]="[mine ? '/app/minha-agenda' : '/app/agenda', a.id]"
                queryParamsHandling="preserve"
              >
                <span class="item__time">{{ time(a) }}</span>
                <span class="item__body">
                  @if (isCurrent(a)) {
                    <span class="item__now">{{ t('agenda.now') }}</span>
                  }
                  <span class="item__patient">{{ name(a) }}</span>
                  <span class="item__service">{{ a.serviceName }}</span>
                  <app-status-badge [tone]="tone(a)" [label]="t(statusLabel(a))" />
                </span>
                <app-icon class="item__chevron" name="chevron-right" />
              </a>
            </li>
          </ng-template></main
      ></ion-content>
    </ng-container>
  `,
})
export class AgendaPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly session = inject(SessionStore);
  private readonly scheduling = inject(SchedulingService);
  private readonly directory = inject(ClinicianDirectory);
  protected readonly realtime = inject(RealtimeService);
  protected readonly viewport = inject(Viewport);

  protected readonly views = VIEWS;
  protected readonly weekdayHeads = ['seg', 'ter', 'qua', 'qui', 'sex', 'sáb', 'dom'];
  /** "Minha agenda": clinician fixed to the signed-in user. */
  protected readonly mine = !!this.route.snapshot.data['mine'];

  private readonly params = toSignal(this.route.queryParamMap, { requireSync: false });
  protected readonly zone = signal(FALLBACK_TIME_ZONE);
  protected readonly appointments = signal<AppointmentResponse[]>([]);
  protected readonly clinicians = signal<ClinicianOption[]>([]);
  /** Wall clock, refreshed every minute, drives the "Agora" marker. */
  protected readonly now = signal(new Date());
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  protected readonly showCancelled = signal(false);
  private requestId = 0;

  private readonly unitId = computed(() => this.session.activeUnit()?.id ?? null);
  protected readonly canWrite = computed(() => this.session.hasPermission('scheduling.write'));
  protected readonly todayYmd = computed(() => todayInZone(this.zone()));
  protected readonly zoneDiffers = computed(
    () => this.zone() !== Intl.DateTimeFormat().resolvedOptions().timeZone,
  );

  protected readonly day = computed(() => {
    const d = this.params()?.get('d') ?? null;
    return parseYmd(d) ? (d as string) : this.todayYmd();
  });
  protected readonly view = computed<CalendarView>(() => {
    const v = this.params()?.get('v');
    return VIEWS.includes(v as CalendarView) ? (v as CalendarView) : 'dia';
  });
  protected readonly clinicianId = computed(() =>
    this.mine ? (this.session.context()?.user.id ?? null) : (this.params()?.get('c') ?? null),
  );

  protected readonly visible = computed(() =>
    this.appointments().filter((a) => this.showCancelled() || !isCancelled(a.status)),
  );
  private readonly byDay = computed(() => groupByDay(this.visible(), this.zone()));
  protected readonly weekDays = computed(() => {
    const w = windowFor('semana', this.day(), this.zone());
    return daysBetween(w.firstDay, w.lastDay);
  });
  protected readonly cells = computed(() => monthCells(this.day()));
  protected readonly newParams = computed(() => ({
    d: this.day(),
    c: this.clinicianId() ?? undefined,
  }));
  protected readonly periodLabel = computed(() => {
    const day = this.day();
    if (this.view() === 'mes') return formatMonth(day);
    if (this.view() === 'dia') return formatDayLong(day);
    const days = this.weekDays();
    return `${formatDayLong(days[0])} – ${formatDayLong(days[6])}`;
  });

  constructor() {
    const tick = setInterval(() => this.now.set(new Date()), 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
    effect(() => {
      const unit = this.unitId();
      if (unit)
        untracked(() => void this.directory.list(unit).then((list) => this.clinicians.set(list)));
    });
    this.realtime.agendaChanged$
      .pipe(
        filter((e) => e.unitId === this.unitId() && this.inWindow(e.date)),
        debounceTime(REALTIME_DEBOUNCE_MS),
        takeUntilDestroyed(),
      )
      .subscribe(() => void this.load(true));
    // Events may have been missed while disconnected.
    this.realtime.connected$.pipe(takeUntilDestroyed()).subscribe(() => void this.load(true));
    effect(() => {
      this.unitId();
      this.day();
      this.view();
      this.clinicianId();
      this.showCancelled();
      untracked(() => void this.load());
    });
  }

  /** `silent` keeps the list on screen (realtime reloads): no skeleton, and a failure keeps the old data. */
  async load(silent = false): Promise<void> {
    const unit = this.unitId();
    if (!unit) return;
    const request = ++this.requestId;
    if (!silent) {
      this.loading.set(true);
      this.failed.set(false);
    }
    const zone = await this.scheduling.timeZoneOf(unit);
    this.zone.set(zone);
    const w = windowFor(this.view(), this.day(), zone);
    const result = await this.scheduling.list(
      unit,
      w.from,
      w.to,
      this.clinicianId(),
      this.showCancelled(),
    );
    if (request !== this.requestId) return;
    if (result.ok) {
      this.appointments.set(result.data);
      this.failed.set(false);
    } else if (!silent) {
      this.failed.set(true);
    }
    this.loading.set(false);
  }

  /** True when the changed day is inside what the page shows (day, week or month window). */
  private inWindow(date: string): boolean {
    const w = windowFor(this.view(), this.day(), this.zone());
    return date >= w.firstDay && date <= w.lastDay;
  }

  protected go(change: Record<string, string | null>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        d: this.day(),
        v: this.view(),
        c: this.mine ? null : this.clinicianId(),
        ...change,
      },
      queryParamsHandling: 'merge',
    });
  }

  protected step(direction: 1 | -1): void {
    this.go({ d: stepDate(this.view(), this.day(), direction) });
  }

  protected today(): void {
    this.go({ d: this.todayYmd() });
  }

  protected setCancelled(value: boolean): void {
    this.showCancelled.set(value);
  }

  /** "Minha agenda · Qua, 23 dez": the day goes in the title, so the day view needs no extra line. */
  protected title(t: (key: string) => string): string {
    if (!this.mine) return t('agenda.title');
    return this.view() === 'dia'
      ? `${t('agenda.mineTitle')} · ${formatDayShort(this.day())}`
      : t('agenda.mineTitle');
  }

  protected readonly showPeriod = computed(() => !(this.mine && this.view() === 'dia'));

  protected viewOptions(t: (key: string) => string) {
    return this.views.map((v) => ({ value: v, label: t(`agenda.views.${v}`) }));
  }

  protected isCurrent(a: AppointmentResponse): boolean {
    return this.day() === this.todayYmd() && this.view() === 'dia' && isNow(a, this.now());
  }

  protected newAppointment(): void {
    void this.router.navigate(['/app/agenda/nova'], { queryParams: this.newParams() });
  }

  protected itemsOf(day: string): AppointmentResponse[] {
    return this.byDay().get(day) ?? [];
  }

  protected count(day: string): number {
    return this.itemsOf(day).length;
  }

  protected dayAria(day: string, t: (key: string, params?: object) => string): string {
    return t('agenda.dayAria', { day: formatDayLong(day), count: this.count(day) });
  }

  protected dayLong = formatDayLong;
  protected weekday = formatWeekday;

  protected time(a: AppointmentResponse): string {
    return timeInZone(a.startsAt, this.zone());
  }

  protected name(a: AppointmentResponse): string {
    return patientName(a.patient);
  }

  protected tone = (a: AppointmentResponse) => statusTone(a.status);
  protected statusLabel = (a: AppointmentResponse) => statusKey(a.status);
  protected cancelled = (a: AppointmentResponse) => isCancelled(a.status);
}
