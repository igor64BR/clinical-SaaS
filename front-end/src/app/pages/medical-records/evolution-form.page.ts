import {
  ChangeDetectionStrategy,
  Component,
  HostListener,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionStore } from '../../core/session/session.store';
import { SchedulingService } from '../agenda/scheduling.service';
import {
  FALLBACK_TIME_ZONE,
  addDays,
  isCancelled,
  startOfDayUtc,
  timeInZone,
  todayInZone,
} from '../agenda/scheduling-rules';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppFieldError } from '../../ui/field-error/field-error.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { MedicalRecordsNoAccess } from './medical-records-no-access.component';
import { READ_PERMISSION } from './medical-records-rules';
import { MedicalRecordsService } from './medical-records.service';
import type { HasUnsavedChanges } from './unsaved-changes.guard';

interface AppointmentOption {
  id: string;
  label: string;
}

/** New evolution: text required, appointment of the day optional. No server draft; leaving asks first. */
@Component({
  selector: 'app-evolution-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonButton,
    AppAlertBanner,
    AppFieldError,
    AppInnerHeader,
    MedicalRecordsNoAccess,
  ],
  styleUrls: ['../agenda/agenda-form.styles.scss', './record.styles.scss'],
  template: `
    <ng-container *transloco="let t">
      @if (!canRead() || forbidden()) {
        <app-medical-records-no-access />
      } @else {
        <app-inner-header
          [title]="t('medicalRecords.form.title')"
          [backLink]="'/app/pacientes/' + id() + '/prontuario'"
        />
        <form class="form" novalidate (submit)="$event.preventDefault(); save()">
          @if (failed()) {
            <app-alert-banner tone="critical" [title]="t('medicalRecords.form.saveFailed')" />
          }
          <label class="field">
            <span>{{ t('medicalRecords.form.text') }}</span>
            <textarea
              rows="8"
              [value]="text()"
              [attr.aria-invalid]="showError() ? 'true' : null"
              (input)="text.set($any($event.target).value)"
            ></textarea>
            @if (showError()) {
              <app-field-error [message]="t('medicalRecords.form.textRequired')" />
            }
          </label>
          @if (options().length) {
            <label class="field">
              <span>{{ t('medicalRecords.form.appointment') }}</span>
              <select [value]="appointment()" (change)="appointment.set($any($event.target).value)">
                <option value="">{{ t('medicalRecords.form.noAppointment') }}</option>
                @for (o of options(); track o.id) {
                  <option [value]="o.id" [selected]="o.id === appointment()">{{ o.label }}</option>
                }
              </select>
            </label>
          }
          <p class="meta">{{ t('medicalRecords.form.immutable') }}</p>
          <div class="actions">
            <ion-button type="submit" [disabled]="busy()">
              {{ t(busy() ? 'medicalRecords.form.saving' : 'medicalRecords.form.save') }}
            </ion-button>
          </div>
        </form>
      }
    </ng-container>
  `,
})
export class EvolutionFormPage implements HasUnsavedChanges {
  readonly id = input.required<string>();
  /** Pre-selected when coming from an appointment. */
  readonly appointmentId = input<string>();

  private readonly service = inject(MedicalRecordsService);
  private readonly scheduling = inject(SchedulingService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);

  protected readonly text = signal('');
  protected readonly appointment = signal('');
  protected readonly options = signal<AppointmentOption[]>([]);
  protected readonly attempted = signal(false);
  protected readonly busy = signal(false);
  protected readonly failed = signal(false);
  protected readonly forbidden = signal(false);
  private saved = false;

  protected readonly canRead = computed(() => this.session.permissions().has(READ_PERMISSION));
  protected readonly showError = computed(() => this.attempted() && !this.text().trim());

  constructor() {
    effect(() => {
      const id = this.id();
      const preselected = this.appointmentId() ?? '';
      if (this.canRead()) untracked(() => void this.loadAppointments(id, preselected));
    });
  }

  hasUnsavedChanges(): boolean {
    return !this.saved && this.text().trim().length > 0;
  }

  @HostListener('window:beforeunload', ['$event'])
  protected warnOnUnload(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges()) event.preventDefault();
  }

  protected async save(): Promise<void> {
    this.attempted.set(true);
    if (!this.text().trim() || this.busy()) return;
    this.busy.set(true);
    this.failed.set(false);
    const result = await this.service.createEvolution(this.id(), {
      text: this.text().trim(),
      appointmentId: this.appointment() || null,
      specialtyPayload: null,
    });
    this.busy.set(false);
    if (!result.ok) {
      if (result.status === 403) this.forbidden.set(true);
      else this.failed.set(true);
      return;
    }
    this.saved = true;
    await this.router.navigate(['/app/pacientes', this.id(), 'prontuario']);
  }

  /** Today's live appointments of this patient in the active unit. */
  private async loadAppointments(patientId: string, preselected: string): Promise<void> {
    const unitId = this.session.activeUnit()?.id;
    if (!unitId) return;
    const zone = await this.scheduling.timeZoneOf(unitId).catch(() => FALLBACK_TIME_ZONE);
    const today = todayInZone(zone);
    const result = await this.scheduling.list(
      unitId,
      startOfDayUtc(today, zone),
      startOfDayUtc(addDays(today, 1), zone),
    );
    const found = result.ok
      ? result.data.filter((a) => a.patient.id === patientId && !isCancelled(a.status))
      : [];
    const list: AppointmentOption[] = found.map((a) => ({
      id: a.id,
      label: `${a.serviceName} · ${timeInZone(a.startsAt, zone)}`,
    }));
    this.options.set(list);
    if (preselected && list.some((o) => o.id === preselected)) this.appointment.set(preselected);
  }
}
