import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonCheckbox } from '@ionic/angular/ion-checkbox';
import { IonContent } from '@ionic/angular/ion-content';
import { IonSelect } from '@ionic/angular/ion-select';
import { IonSelectOption } from '@ionic/angular/ion-select-option';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PatientSummary, ServiceResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppActionBar } from '../../ui/action-bar/action-bar.component';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppDateTimePicker } from '../../ui/date-time-picker/date-time-picker.component';
import { pickerLabels } from '../../ui/date-time-picker/picker-labels';
import { AppField } from '../../ui/field/field.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { displayName } from '../patients/patient-rules';
import { PatientsService } from '../patients/patients.service';
import { ClinicianDirectory, ClinicianOption } from './clinician-directory.service';
import { SchedulingService, isConflict } from './scheduling.service';
import { SlotPicker } from './slot-picker.component';
import { parseYmd, todayInZone } from './scheduling-rules';

const MIN_TERM = 3;
const DEBOUNCE_MS = 300;

/** Create an appointment: patient, service, clinician, then a free slot from the availability API. */
@Component({
  selector: 'app-appointment-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    IonCheckbox,
    IonSelect,
    IonSelectOption,
    AppDateTimePicker,
    AppField,
    AppActionBar,
    AppAlertBanner,
    AppInnerHeader,
    SlotPicker,
  ],
  styleUrl: './agenda-form.styles.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content
        ><main class="app-page">
          <app-inner-header [title]="t('agenda.create.title')" [backLink]="'/app/agenda'" />
          <form id="appointment-form" class="form" (submit)="$event.preventDefault(); save()">
            @if (message(); as text) {
              <app-alert-banner [tone]="messageTone()" [title]="t(text)" />
            }

            <div class="field">
              <label for="patient-q"
                ><span>{{ t('agenda.create.patient') }}</span></label
              >
              @if (patient(); as p) {
                <div class="check patient">
                  <strong>{{ patientLabel(p) }}</strong>
                  <ion-button size="small" fill="outline" (click)="patient.set(null)">
                    {{ t('agenda.create.changePatient') }}
                  </ion-button>
                </div>
              } @else {
                <input
                  id="patient-q"
                  type="search"
                  autocomplete="off"
                  [placeholder]="t('agenda.create.patientHint')"
                  (input)="onSearch($any($event.target).value)"
                />
                @if (searched() && !results().length) {
                  <p class="hint">{{ t('agenda.create.noPatient') }}</p>
                }
                <ul class="results">
                  @for (r of results(); track r.id) {
                    <li>
                      <button type="button" aria-pressed="false" (click)="choosePatient(r)">
                        {{ patientLabel(r) }}
                      </button>
                    </li>
                  }
                </ul>
              }
            </div>

            <app-field [label]="t('agenda.create.service')">
              <ion-select
                interface="popover"
                [placeholder]="t('agenda.create.choose')"
                [value]="serviceId()"
                (ionChange)="chooseService($event.detail.value)"
              >
                @for (s of services(); track s.id) {
                  <ion-select-option [value]="s.id"
                    >{{ s.name }} · {{ s.durationMinutes }} min</ion-select-option
                  >
                }
              </ion-select>
            </app-field>

            <app-field [label]="t('agenda.create.clinician')">
              <ion-select
                interface="popover"
                [placeholder]="t('agenda.create.choose')"
                [disabled]="!serviceId()"
                [value]="clinicianId()"
                (ionChange)="chooseClinician($event.detail.value)"
              >
                @for (c of clinicianOptions(); track c.id) {
                  <ion-select-option [value]="c.id">{{ c.name }}</ion-select-option>
                }
              </ion-select>
            </app-field>
            @if (serviceId() && !clinicianOptions().length) {
              <p class="hint">{{ t('agenda.create.noClinician') }}</p>
            }

            <div class="field">
              <span id="date-label">{{ t('agenda.create.date') }}</span>
              <app-date-time-picker
                dateOnly
                [labels]="pickerLabels(t)"
                [placeholder]="t('agenda.create.datePlaceholder')"
                [ariaLabel]="t('agenda.create.date')"
                [doneLabel]="t('common.done')"
                [min]="today()"
                [date]="date()"
                (dateChange)="chooseDate($event ?? '')"
              />
            </div>

            @if (ready()) {
              <fieldset class="field">
                <legend>{{ t('agenda.create.slot') }}</legend>
                <app-slot-picker
                  wheel
                  [unitId]="unitId()!"
                  [clinicianId]="clinicianId()!"
                  [serviceId]="serviceId()!"
                  [date]="date()"
                  [selected]="startsAt()"
                  [reloadKey]="reloadKey()"
                  (picked)="startsAt.set($event)"
                  (loaded)="onLoaded($event)"
                />
              </fieldset>
            }

            <ion-checkbox
              labelPlacement="end"
              justify="start"
              [checked]="confirmed()"
              (ionChange)="confirmed.set($event.detail.checked)"
              >{{ t('agenda.create.alreadyConfirmed') }}</ion-checkbox
            >
          </form>
        </main></ion-content
      >
      <app-action-bar [ariaLabel]="t('agenda.create.actions')">
        <ion-button fill="outline" [routerLink]="'/app/agenda'" queryParamsHandling="preserve">
          {{ t('common.cancel') }}
        </ion-button>
        <ion-button type="submit" form="appointment-form" [disabled]="!canSave() || saving()">
          {{ t('agenda.create.save') }}
        </ion-button>
      </app-action-bar>
    </ng-container>
  `,
})
export class AppointmentFormPage implements OnInit {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly session = inject(SessionStore);
  private readonly patients = inject(PatientsService);
  private readonly scheduling = inject(SchedulingService);
  private readonly directory = inject(ClinicianDirectory);

  protected readonly pickerLabels = pickerLabels;
  protected readonly today = computed(() => todayInZone('America/Sao_Paulo'));
  protected readonly unitId = computed(() => this.session.activeUnit()?.id ?? null);
  protected readonly patient = signal<PatientSummary | null>(null);
  protected readonly results = signal<PatientSummary[]>([]);
  protected readonly searched = signal(false);
  protected readonly services = signal<ServiceResponse[]>([]);
  protected readonly serviceId = signal<string | null>(null);
  protected readonly clinicianId = signal<string | null>(null);
  protected readonly date = signal(todayInZone('America/Sao_Paulo'));
  protected readonly startsAt = signal<string | null>(null);
  protected readonly confirmed = signal(false);
  protected readonly saving = signal(false);
  protected readonly reloadKey = signal(0);
  protected readonly message = signal<string | null>(null);
  protected readonly messageTone = signal<'critical' | 'warning'>('critical');
  private readonly clinicians = signal<ClinicianOption[]>([]);
  private timer: ReturnType<typeof setTimeout> | undefined;

  protected readonly clinicianOptions = computed(() => {
    const unit = this.unitId();
    const ids =
      this.services()
        .find((s) => s.id === this.serviceId())
        ?.clinicians.find((c) => c.unitId === unit)?.clinicianIds ?? [];
    const names = new Map(this.clinicians().map((c) => [c.id, c.name]));
    return ids.map((id) => ({ id, name: names.get(id) ?? id }));
  });
  protected readonly ready = computed(
    () => !!this.unitId() && !!this.serviceId() && !!this.clinicianId() && !!parseYmd(this.date()),
  );
  protected readonly canSave = computed(
    () => !!this.patient() && this.ready() && !!this.startsAt(),
  );

  async ngOnInit(): Promise<void> {
    const params = this.route.snapshot.queryParams;
    if (parseYmd(params['d'])) this.date.set(params['d']);
    const unit = this.unitId();
    if (unit) {
      this.date.set(
        parseYmd(params['d']) ? params['d'] : todayInZone(await this.scheduling.timeZoneOf(unit)),
      );
      this.clinicians.set(await this.directory.list(unit));
    }
    const services = await this.scheduling.services();
    if (services.ok) this.services.set(services.data);
    else this.fail('agenda.create.loadFailed');
    if (params['c']) this.clinicianId.set(params['c']);
  }

  protected patientLabel(p: PatientSummary): string {
    return displayName(p);
  }

  protected onSearch(value: string): void {
    clearTimeout(this.timer);
    const term = value.trim();
    if (term.length < MIN_TERM) {
      this.results.set([]);
      this.searched.set(false);
      return;
    }
    this.timer = setTimeout(async () => {
      const result = await this.patients.search(term);
      this.results.set(result.ok ? result.data.items : []);
      this.searched.set(result.ok);
    }, DEBOUNCE_MS);
  }

  protected choosePatient(p: PatientSummary): void {
    this.patient.set(p);
    this.results.set([]);
  }

  protected chooseService(id: string | null): void {
    if ((id || null) === this.serviceId()) return;
    this.serviceId.set(id || null);
    if (!this.clinicianOptions().some((c) => c.id === this.clinicianId()))
      this.clinicianId.set(null);
    this.startsAt.set(null);
  }

  protected chooseClinician(id: string | null): void {
    if ((id || null) === this.clinicianId()) return;
    this.clinicianId.set(id || null);
    this.startsAt.set(null);
  }

  protected chooseDate(value: string): void {
    if (parseYmd(value)) this.date.set(value);
    this.startsAt.set(null);
  }

  /** Drops a chosen slot that is no longer free after a reload. */
  protected onLoaded(free: string[]): void {
    const current = this.startsAt();
    if (current && !free.includes(current)) this.startsAt.set(null);
  }

  async save(): Promise<void> {
    if (!this.canSave() || this.saving()) return;
    this.saving.set(true);
    this.message.set(null);
    const result = await this.scheduling.create({
      unitId: this.unitId(),
      clinicianId: this.clinicianId(),
      patientId: this.patient()!.id,
      serviceId: this.serviceId(),
      startsAt: this.startsAt(),
      confirmed: this.confirmed(),
    });
    this.saving.set(false);
    if (result.ok) {
      await this.router.navigate(['/app/agenda', result.data.id]);
      return;
    }
    if (isConflict(result)) {
      this.startsAt.set(null);
      this.reloadKey.update((v) => v + 1);
      this.fail('agenda.create.conflict', 'warning');
    } else {
      this.fail('agenda.create.saveFailed');
    }
  }

  private fail(key: string, tone: 'critical' | 'warning' = 'critical'): void {
    this.messageTone.set(tone);
    this.message.set(key);
  }
}
