import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { SelfAppointmentResponse, SelfUnitOption } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppDateTimePicker } from '../../ui/date-time-picker/date-time-picker.component';
import { pickerLabels } from '../../ui/date-time-picker/picker-labels';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import {
  FALLBACK_TIME_ZONE,
  formatDayLong,
  parseYmd,
  timeInZone,
  todayInZone,
  ymdInZone,
} from '../agenda/scheduling-rules';
import { SlotPicker } from '../agenda/slot-picker.component';
import { formatPhone, isChangeable, telHref } from './patient-scheduling-rules';
import {
  PatientSchedulingService,
  isNotice,
  isTaken,
  isUnlinked,
} from './patient-scheduling.service';
import { choiceStyles } from './choice.styles';

type Status = 'loading' | 'ready' | 'error' | 'unlinked' | 'missing';

/** Remarcar: same appointment, same clinician and service, new free slot. The linked charge follows the appointment (RN-38). */
@Component({
  selector: 'app-reschedule-appointment',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppDateTimePicker,
    AppErrorState,
    AppInnerHeader,
    AppSkeletonList,
    SlotPicker,
  ],
  styles: choiceStyles,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <app-inner-header
            [title]="t('patientScheduling.reschedule.title')"
            backLink="/app/minhas-consultas"
          />
          @switch (status()) {
            @case ('loading') {
              <app-skeleton-list [rows]="2" />
            }
            @case ('error') {
              <app-error-state (retry)="load()" />
            }
            @case ('unlinked') {
              <app-alert-banner
                tone="info"
                [title]="t('patientScheduling.unlinked.title')"
                [body]="t('patientScheduling.unlinked.body')"
              />
            }
            @case ('missing') {
              <app-alert-banner
                tone="warning"
                [title]="t('patientScheduling.reschedule.missing')"
              />
              <ion-button routerLink="/app/minhas-consultas">
                {{ t('patientScheduling.book.seeMine') }}
              </ion-button>
            }
            @default {
              @if (locked()) {
                <app-alert-banner
                  tone="warning"
                  [title]="t('patientScheduling.notice.title')"
                  [body]="t('patientScheduling.notice.body')"
                />
                @if (contactPhone(); as phone) {
                  <p class="contact">
                    {{ t('patientScheduling.notice.call') }}
                    <a [href]="telHref(phone)">{{ formatPhone(phone) }}</a>
                  </p>
                }
                <ion-button routerLink="/app/minhas-consultas">
                  {{ t('patientScheduling.book.seeMine') }}
                </ion-button>
              } @else {
                @if (conflict()) {
                  <app-alert-banner
                    tone="warning"
                    [title]="t('patientScheduling.book.takenTitle')"
                    [body]="t('patientScheduling.book.takenBody')"
                  />
                }
                @if (failed()) {
                  <app-alert-banner
                    tone="critical"
                    [title]="t('patientScheduling.reschedule.failed')"
                  />
                }
                @if (appointment(); as a) {
                  <dl class="summary">
                    <div>
                      <dt>{{ t('patientScheduling.reschedule.current') }}</dt>
                      <dd>{{ format(a.startsAt) }}</dd>
                    </div>
                    <div>
                      <dt>{{ t('patientScheduling.book.service') }}</dt>
                      <dd>{{ a.serviceName }}</dd>
                    </div>
                  </dl>
                  <app-alert-banner
                    tone="info"
                    [title]="t('patientScheduling.reschedule.payment')"
                  />
                  <div class="field">
                    <span>{{ t('patientScheduling.book.date') }}</span>
                    <app-date-time-picker
                      dateOnly
                      [labels]="pickerLabels(t)"
                      [placeholder]="t('patientScheduling.book.datePlaceholder')"
                      [ariaLabel]="t('patientScheduling.book.date')"
                      [doneLabel]="t('common.done')"
                      [min]="today()"
                      [date]="date()"
                      (dateChange)="pickDate($event ?? '')"
                    />
                  </div>
                  @if (validDate()) {
                    <fieldset class="field">
                      <legend>{{ t('patientScheduling.reschedule.slot') }}</legend>
                      <app-slot-picker
                        self
                        [zoneId]="zone()"
                        [unitId]="a.unitId"
                        [clinicianId]="a.clinicianId"
                        [serviceId]="a.serviceId"
                        [date]="date()"
                        [selected]="startsAt()"
                        [reloadKey]="reloadKey()"
                        (picked)="startsAt.set($event); conflict.set(false)"
                        (loaded)="onLoaded($event)"
                      />
                    </fieldset>
                  }
                  <div class="actions">
                    <ion-button fill="outline" routerLink="/app/minhas-consultas">
                      {{ t('common.cancel') }}
                    </ion-button>
                    <ion-button [disabled]="!startsAt() || busy()" (click)="confirm()">
                      {{ t('patientScheduling.reschedule.confirm') }}
                    </ion-button>
                  </div>
                }
              }
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class RescheduleAppointmentPage implements OnInit {
  /** Route param. */
  readonly id = input.required<string>();

  private readonly service = inject(PatientSchedulingService);
  private readonly router = inject(Router);

  protected readonly pickerLabels = pickerLabels;
  protected readonly status = signal<Status>('loading');
  protected readonly appointment = signal<SelfAppointmentResponse | null>(null);
  private readonly unit = signal<SelfUnitOption | null>(null);
  protected readonly date = signal('');
  protected readonly startsAt = signal<string | null>(null);
  protected readonly reloadKey = signal(0);
  protected readonly conflict = signal(false);
  protected readonly failed = signal(false);
  protected readonly busy = signal(false);
  protected readonly locked = signal(false);
  protected readonly contactPhone = signal<string | null>(null);
  protected readonly telHref = telHref;
  protected readonly formatPhone = formatPhone;

  protected readonly zone = computed(() => this.unit()?.timeZone ?? FALLBACK_TIME_ZONE);
  protected readonly today = computed(() => todayInZone(this.zone()));
  protected readonly validDate = computed(() => !!parseYmd(this.date()));

  ngOnInit(): Promise<void> {
    return this.load();
  }

  async load(): Promise<void> {
    this.status.set('loading');
    const [list, options] = await Promise.all([
      this.service.appointments(),
      this.service.options(),
    ]);
    if (!list.ok) {
      this.status.set(isUnlinked(list) ? 'unlinked' : 'error');
      return;
    }
    const found = list.data.find((a) => a.id === this.id());
    if (!found) {
      this.status.set('missing');
      return;
    }
    this.appointment.set(found);
    this.unit.set(options.ok ? (options.data.find((u) => u.id === found.unitId) ?? null) : null);
    this.locked.set(!isChangeable(found));
    this.contactPhone.set(found.unitPhone ?? null);
    // Start on the day of the appointment: most changes move it by a few hours or days.
    this.date.set(ymdInZone(found.startsAt, this.zone()));
    this.status.set('ready');
  }

  protected pickDate(value: string): void {
    this.date.set(value);
    this.startsAt.set(null);
    this.conflict.set(false);
  }

  protected onLoaded(free: string[]): void {
    const chosen = this.startsAt();
    if (chosen && !free.includes(chosen)) this.startsAt.set(null);
  }

  protected format(iso: string): string {
    const zone = this.zone();
    return `${formatDayLong(ymdInZone(iso, zone))} · ${timeInZone(iso, zone)}`;
  }

  protected async confirm(): Promise<void> {
    const startsAt = this.startsAt();
    if (!startsAt) return;
    this.busy.set(true);
    this.failed.set(false);
    const result = await this.service.reschedule(this.id(), startsAt);
    this.busy.set(false);
    if (result.ok) {
      await this.router.navigateByUrl('/app/minhas-consultas', { state: { flash: 'rescheduled' } });
    } else if (isNotice(result)) {
      this.contactPhone.set(result.unitPhone ?? this.appointment()?.unitPhone ?? null);
      this.locked.set(true);
    } else if (isTaken(result)) {
      this.conflict.set(true);
      this.startsAt.set(null);
      this.reloadKey.update((n) => n + 1);
    } else {
      this.failed.set(true);
    }
  }
}
