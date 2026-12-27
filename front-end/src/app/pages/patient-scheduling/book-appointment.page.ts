import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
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
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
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
import {
  bookedKey,
  formatPhone,
  cliniciansFor,
  serviceChoices,
  telHref,
  unitsOffering,
} from './patient-scheduling-rules';
import {
  PatientSchedulingService,
  isNotice,
  isTaken,
  isUnlinked,
} from './patient-scheduling.service';
import { choiceStyles } from './choice.styles';

type Step = 'service' | 'unit' | 'clinician' | 'when' | 'review' | 'done';
type Status = 'loading' | 'ready' | 'error' | 'unlinked';

/** Nova consulta: service, unit, clinician, free slot, review. Only free slots of /me/availability are offered. */
@Component({
  selector: 'app-book-appointment',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppDateTimePicker,
    AppEmptyState,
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
            [title]="t('patientScheduling.book.title')"
            backLink="/app/minhas-consultas"
          />

          @switch (status()) {
            @case ('loading') {
              <app-skeleton-list [rows]="3" />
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
            @default {
              @if (!units().length) {
                <app-empty-state
                  icon="calendar"
                  [title]="t('patientScheduling.book.noneTitle')"
                  [description]="t('patientScheduling.book.noneText')"
                />
              } @else {
                @if (step() !== 'done') {
                  <p class="progress" aria-live="polite">
                    {{ t('patientScheduling.book.progress', { n: position(), total: total() }) }}
                  </p>
                }

                @if (conflict()) {
                  <app-alert-banner
                    tone="warning"
                    [title]="t('patientScheduling.book.takenTitle')"
                    [body]="t('patientScheduling.book.takenBody')"
                  />
                }
                @if (tooSoon()) {
                  <app-alert-banner
                    tone="warning"
                    [title]="t('patientScheduling.book.tooSoonTitle')"
                    [body]="t('patientScheduling.book.tooSoonBody')"
                  />
                  @if (contactPhone(); as phone) {
                    <p class="contact">
                      {{ t('patientScheduling.notice.call') }}
                      <a [href]="telHref(phone)">{{ formatPhone(phone) }}</a>
                    </p>
                  }
                }
                @if (failed()) {
                  <app-alert-banner tone="critical" [title]="t('patientScheduling.book.failed')" />
                }

                @switch (step()) {
                  @case ('service') {
                    <h2>{{ t('patientScheduling.book.service') }}</h2>
                    <ul class="choices">
                      @for (s of services(); track s.id) {
                        <li>
                          <button type="button" (click)="pickService(s.id)">
                            <strong>{{ s.name }}</strong>
                            <span>{{
                              t('patientScheduling.book.minutes', { n: s.durationMinutes })
                            }}</span>
                          </button>
                        </li>
                      }
                    </ul>
                  }
                  @case ('unit') {
                    <h2>{{ t('patientScheduling.book.unit') }}</h2>
                    <ul class="choices">
                      @for (u of unitChoices(); track u.id) {
                        <li>
                          <button type="button" (click)="pickUnit(u.id)">
                            <strong>{{ u.name }}</strong>
                          </button>
                        </li>
                      }
                    </ul>
                  }
                  @case ('clinician') {
                    <h2>{{ t('patientScheduling.book.clinician') }}</h2>
                    <ul class="choices">
                      @for (c of clinicianChoices(); track c.id) {
                        <li>
                          <button type="button" (click)="pickClinician(c.id)">
                            <strong>{{ c.name }}</strong>
                          </button>
                        </li>
                      }
                    </ul>
                  }
                  @case ('when') {
                    <h2>{{ t('patientScheduling.book.when') }}</h2>
                    <div class="field">
                      <span id="date-label">{{ t('patientScheduling.book.date') }}</span>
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
                        <legend>{{ t('patientScheduling.book.slot') }}</legend>
                        <app-slot-picker
                          self
                          [zoneId]="zone()"
                          [unitId]="unitId()!"
                          [clinicianId]="clinicianId()!"
                          [serviceId]="serviceId()!"
                          [date]="date()"
                          [selected]="startsAt()"
                          [reloadKey]="reloadKey()"
                          (picked)="startsAt.set($event); conflict.set(false)"
                          (loaded)="onLoaded($event)"
                        />
                      </fieldset>
                    }
                  }
                  @case ('review') {
                    <h2>{{ t('patientScheduling.book.review') }}</h2>
                    <dl class="summary">
                      <div>
                        <dt>{{ t('patientScheduling.book.service') }}</dt>
                        <dd>{{ serviceName() }}</dd>
                      </div>
                      <div>
                        <dt>{{ t('patientScheduling.book.unit') }}</dt>
                        <dd>{{ unit()?.name }}</dd>
                      </div>
                      <div>
                        <dt>{{ t('patientScheduling.book.clinician') }}</dt>
                        <dd>{{ clinicianName() }}</dd>
                      </div>
                      <div>
                        <dt>{{ t('patientScheduling.book.when') }}</dt>
                        <dd>{{ whenLabel() }}</dd>
                      </div>
                    </dl>
                  }
                  @case ('done') {
                    @if (booked(); as b) {
                      <app-alert-banner
                        tone="success"
                        [title]="t('patientScheduling.book.doneTitle')"
                        [body]="t(doneKey())"
                      />
                      <dl class="summary">
                        <div>
                          <dt>{{ t('patientScheduling.book.when') }}</dt>
                          <dd>{{ whenOf(b) }}</dd>
                        </div>
                        <div>
                          <dt>{{ t('patientScheduling.book.service') }}</dt>
                          <dd>{{ b.serviceName }}</dd>
                        </div>
                      </dl>
                      <ion-button routerLink="/app/minhas-consultas">
                        {{ t('patientScheduling.book.seeMine') }}
                      </ion-button>
                    }
                  }
                }

                @if (step() !== 'done') {
                  <div class="actions">
                    @if (canGoBack()) {
                      <ion-button fill="outline" (click)="back()">{{
                        t('common.back')
                      }}</ion-button>
                    }
                    @if (step() === 'when') {
                      <ion-button [disabled]="!startsAt()" (click)="toReview()">
                        {{ t('patientScheduling.book.next') }}
                      </ion-button>
                    }
                    @if (step() === 'review') {
                      <ion-button [disabled]="busy()" (click)="confirm()">
                        {{ t('patientScheduling.book.confirm') }}
                      </ion-button>
                    }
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
export class BookAppointmentPage implements OnInit {
  private readonly service = inject(PatientSchedulingService);
  private readonly router = inject(Router);

  protected readonly pickerLabels = pickerLabels;
  protected readonly status = signal<Status>('loading');
  protected readonly units = signal<SelfUnitOption[]>([]);
  protected readonly step = signal<Step>('service');
  /** Steps already visited, so Back skips the ones answered automatically. */
  private readonly trail = signal<Step[]>([]);
  protected readonly serviceId = signal<string | null>(null);
  protected readonly unitId = signal<string | null>(null);
  protected readonly clinicianId = signal<string | null>(null);
  protected readonly date = signal('');
  protected readonly startsAt = signal<string | null>(null);
  protected readonly reloadKey = signal(0);
  protected readonly conflict = signal(false);
  protected readonly failed = signal(false);
  protected readonly tooSoon = signal(false);
  protected readonly contactPhone = signal<string | null>(null);
  protected readonly telHref = telHref;
  protected readonly formatPhone = formatPhone;
  protected readonly busy = signal(false);
  protected readonly booked = signal<SelfAppointmentResponse | null>(null);

  protected readonly services = computed(() => serviceChoices(this.units()));
  protected readonly unitChoices = computed(() =>
    unitsOffering(this.units(), this.serviceId() ?? ''),
  );
  protected readonly clinicianChoices = computed(() =>
    cliniciansFor(this.units(), this.unitId() ?? '', this.serviceId() ?? ''),
  );
  protected readonly unit = computed(() => this.units().find((u) => u.id === this.unitId()));
  protected readonly zone = computed(() => this.unit()?.timeZone ?? FALLBACK_TIME_ZONE);
  protected readonly today = computed(() => todayInZone(this.zone()));
  protected readonly validDate = computed(() => !!parseYmd(this.date()));
  protected readonly serviceName = computed(
    () => this.services().find((s) => s.id === this.serviceId())?.name ?? '',
  );
  protected readonly clinicianName = computed(
    () => this.clinicianChoices().find((c) => c.id === this.clinicianId())?.name ?? '',
  );
  protected readonly whenLabel = computed(() => this.format(this.startsAt()));
  protected readonly doneKey = computed(() => bookedKey(this.booked()?.status ?? ''));
  protected readonly canGoBack = computed(() => this.trail().length > 0);
  protected readonly total = computed(() => 5);
  protected readonly position = computed(
    () => ({ service: 1, unit: 2, clinician: 3, when: 4, review: 5, done: 5 })[this.step()],
  );

  ngOnInit(): Promise<void> {
    return this.load();
  }

  async load(): Promise<void> {
    this.status.set('loading');
    const result = await this.service.options();
    if (!result.ok) {
      this.status.set(isUnlinked(result) ? 'unlinked' : 'error');
      return;
    }
    this.units.set(result.data);
    this.status.set('ready');
    this.step.set('service');
    // A single service goes straight to the next question.
    if (this.services().length === 1) this.pickService(this.services()[0].id, true);
  }

  protected pickService(id: string, auto = false): void {
    this.serviceId.set(id);
    this.unitId.set(null);
    this.clinicianId.set(null);
    this.resetWhen();
    const units = this.unitChoices();
    if (units.length === 1) {
      this.unitId.set(units[0].id);
      this.afterUnit(auto ? [] : ['service']);
    } else {
      this.go('unit', auto ? [] : ['service']);
    }
  }

  protected pickUnit(id: string): void {
    this.unitId.set(id);
    this.clinicianId.set(null);
    this.resetWhen();
    this.afterUnit(['unit']);
  }

  private afterUnit(path: Step[]): void {
    const clinicians = this.clinicianChoices();
    if (clinicians.length === 1) {
      this.clinicianId.set(clinicians[0].id);
      this.startWhen(path);
    } else {
      this.go('clinician', path);
    }
  }

  protected pickClinician(id: string): void {
    this.clinicianId.set(id);
    this.resetWhen();
    this.startWhen(['clinician']);
  }

  private startWhen(path: Step[]): void {
    this.date.set(this.today());
    this.go('when', path);
  }

  protected pickDate(value: string): void {
    this.date.set(value);
    this.startsAt.set(null);
    this.conflict.set(false);
  }

  /** Drops a stale choice when the day's list no longer holds it. */
  protected onLoaded(free: string[]): void {
    const chosen = this.startsAt();
    if (chosen && !free.includes(chosen)) this.startsAt.set(null);
  }

  protected toReview(): void {
    if (this.startsAt()) this.go('review', ['when']);
  }

  protected back(): void {
    const previous = this.trail().at(-1);
    if (!previous) return;
    this.trail.update((list) => list.slice(0, -1));
    this.conflict.set(false);
    this.failed.set(false);
    this.step.set(previous);
  }

  protected async confirm(): Promise<void> {
    const [unitId, clinicianId, serviceId, startsAt] = [
      this.unitId(),
      this.clinicianId(),
      this.serviceId(),
      this.startsAt(),
    ];
    if (!unitId || !clinicianId || !serviceId || !startsAt) return;
    this.busy.set(true);
    this.failed.set(false);
    this.tooSoon.set(false);
    const result = await this.service.book({ unitId, clinicianId, serviceId, startsAt });
    this.busy.set(false);
    if (result.ok) {
      this.booked.set(result.data);
      this.trail.set([]);
      this.step.set('done');
    } else if (isTaken(result)) {
      // Somebody took the time: warn, drop the choice and reload the day.
      this.conflict.set(true);
      this.startsAt.set(null);
      this.reloadKey.update((n) => n + 1);
      this.step.set('when');
    } else if (isNotice(result)) {
      // Inside the minimum notice of the unit: show how to reach the clinic and let the patient pick another time.
      this.tooSoon.set(true);
      this.contactPhone.set(result.unitPhone ?? null);
      this.startsAt.set(null);
      this.reloadKey.update((n) => n + 1);
      this.step.set('when');
    } else {
      this.failed.set(true);
    }
  }

  protected whenOf(a: SelfAppointmentResponse): string {
    return this.format(a.startsAt);
  }

  private format(iso: string | null): string {
    if (!iso) return '';
    const zone = this.zone();
    return `${formatDayLong(ymdInZone(iso, zone))} · ${timeInZone(iso, zone)}`;
  }

  private resetWhen(): void {
    this.startsAt.set(null);
    this.conflict.set(false);
    this.failed.set(false);
  }

  private go(next: Step, push: Step[]): void {
    const from = this.step();
    this.trail.update((list) => (push.length ? [...list, from] : list));
    this.step.set(next);
  }
}
