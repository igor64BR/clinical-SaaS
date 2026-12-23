import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { AppointmentResponse } from '../../api/generated/types.gen';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';
import { SessionStore } from '../../core/session/session.store';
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
  formatMonth,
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

/** Day / week / month calendar of the active unit. State lives in the URL (d, v, c). */
@Component({
  selector: 'app-agenda',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    IonContent,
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
  styleUrl: './agenda.page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content
        ><main class="app-page">
          <header class="head">
            <h1 class="app-page__title head__title">
              {{ mine ? t('agenda.mineTitle') : t('agenda.title') }}
            </h1>
            <ion-button fill="outline" routerLink="/app/agenda/expediente">
              <app-icon slot="start" name="clock" />
              {{ t('agenda.hours') }}
            </ion-button>
            <ion-button
              *hasPermission="'scheduling.write'"
              [routerLink]="'/app/agenda/nova'"
              [queryParams]="newParams()"
            >
              <app-icon slot="start" name="plus" />
              {{ t('agenda.new') }}
            </ion-button>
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
            <div class="views" role="group" [attr.aria-label]="t('agenda.viewLabel')">
              @for (v of views; track v) {
                <button type="button" [attr.aria-pressed]="view() === v" (click)="go({ v })">
                  {{ t('agenda.views.' + v) }}
                </button>
              }
            </div>
          </div>

          <p class="period" aria-live="polite">{{ periodLabel() }}</p>

          <div class="filters">
            @if (!mine && clinicians().length) {
              <label class="select">
                <span>{{ t('agenda.clinician') }}</span>
                <select
                  [value]="clinicianId() ?? ''"
                  (change)="go({ c: $any($event.target).value || null })"
                >
                  <option value="">{{ t('agenda.allClinicians') }}</option>
                  @for (c of clinicians(); track c.id) {
                    <option [value]="c.id" [selected]="c.id === clinicianId()">{{ c.name }}</option>
                  }
                </select>
              </label>
            }
            <button
              type="button"
              class="chip"
              [attr.aria-pressed]="showCancelled()"
              (click)="toggleCancelled()"
            >
              {{ t('agenda.showCancelled') }}
            </button>
          </div>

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
            <li class="item" [class.item--cancelled]="cancelled(a)">
              <a
                class="item__link"
                [routerLink]="['/app/agenda', a.id]"
                queryParamsHandling="preserve"
              >
                <span class="item__time">{{ time(a) }}</span>
                <span class="item__body">
                  <span class="item__patient">{{ name(a) }}</span>
                  <span class="item__service">{{ a.serviceName }}</span>
                </span>
                <app-status-badge [tone]="tone(a)" [label]="t(statusLabel(a))" />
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

  protected readonly views = VIEWS;
  protected readonly weekdayHeads = ['seg', 'ter', 'qua', 'qui', 'sex', 'sáb', 'dom'];
  /** "Minha agenda": clinician fixed to the signed-in user. */
  protected readonly mine = !!this.route.snapshot.data['mine'];

  private readonly params = toSignal(this.route.queryParamMap, { requireSync: false });
  protected readonly zone = signal(FALLBACK_TIME_ZONE);
  protected readonly appointments = signal<AppointmentResponse[]>([]);
  protected readonly clinicians = signal<ClinicianOption[]>([]);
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
    effect(() => {
      const unit = this.unitId();
      if (unit)
        untracked(() => void this.directory.list(unit).then((list) => this.clinicians.set(list)));
    });
    effect(() => {
      this.unitId();
      this.day();
      this.view();
      this.clinicianId();
      this.showCancelled();
      untracked(() => void this.load());
    });
  }

  async load(): Promise<void> {
    const unit = this.unitId();
    if (!unit) return;
    const request = ++this.requestId;
    this.loading.set(true);
    this.failed.set(false);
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
    if (result.ok) this.appointments.set(result.data);
    else this.failed.set(true);
    this.loading.set(false);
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

  protected toggleCancelled(): void {
    this.showCancelled.update((v) => !v);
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
