import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { AppointmentResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { Outcome } from '../patients/patients.service';
import { SchedulingService, isConflict } from './scheduling.service';
import { SlotPicker } from './slot-picker.component';
import {
  AppointmentAction,
  FALLBACK_TIME_ZONE,
  availableActions,
  formatDayLong,
  parseYmd,
  patientName,
  statusKey,
  statusTone,
  timeInZone,
  ymdInZone,
} from './scheduling-rules';

type Mode = 'view' | 'cancel' | 'reschedule';

/** Appointment detail: only the actions RN-01 allows for the current status. No clinical data. */
@Component({
  selector: 'app-appointment-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    IonContent,
    RouterLink,
    TranslocoDirective,
    IonButton,
    AppAlertBanner,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    SlotPicker,
  ],
  styleUrl: './agenda-form.styles.scss',
  styles: `
    .app-page {
      max-width: 560px;
    }
    dl {
      display: grid;
      grid-template-columns: max-content 1fr;
      gap: var(--app-space-2) var(--app-space-4);
      margin: 0 0 var(--app-space-4);
    }
    dt {
      color: var(--app-color-text-muted);
    }
    dd {
      margin: 0;
      overflow-wrap: anywhere;
    }
    .panel {
      display: grid;
      gap: var(--app-space-3);
      margin-top: var(--app-space-4);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content
        ><main class="app-page">
          <app-inner-header [title]="t('agenda.detail.title')" backLink="/app/agenda" />
          @if (message(); as text) {
            <app-alert-banner [tone]="messageTone()" [title]="t(text)" />
          }
          @if (failed()) {
            <app-alert-banner tone="critical" [title]="t('agenda.detail.loadFailed')" />
          } @else if (!appointment()) {
            <app-skeleton-list [rows]="4" />
          } @else {
            @let a = appointment()!;
            <dl>
              <dt>{{ t('agenda.detail.patient') }}</dt>
              <dd>{{ name() }}</dd>
              <dt>{{ t('agenda.detail.service') }}</dt>
              <dd>{{ a.serviceName }}</dd>
              <dt>{{ t('agenda.detail.when') }}</dt>
              <dd>{{ when() }}</dd>
              <dt>{{ t('agenda.detail.status') }}</dt>
              <dd><app-status-badge [tone]="tone()" [label]="t(statusLabel())" /></dd>
              @if (a.cancelReason) {
                <dt>{{ t('agenda.detail.reason') }}</dt>
                <dd>{{ a.cancelReason }}</dd>
              }
            </dl>

            @if (mode() === 'view' && canOpenRecord()) {
              <div class="actions">
                <ion-button
                  fill="outline"
                  [routerLink]="['/app/pacientes', a.patient.id, 'prontuario']"
                  [queryParams]="{ appointmentId: a.id }"
                >
                  {{ t('medicalRecords.openFromAppointment') }}
                </ion-button>
              </div>
            }

            @if (mode() === 'view' && canWrite()) {
              <div class="actions">
                @for (action of actions(); track action) {
                  <ion-button
                    [fill]="action === 'confirm' || action === 'complete' ? 'solid' : 'outline'"
                    [disabled]="busy()"
                    (click)="run(action)"
                  >
                    {{ t('agenda.actions.' + action) }}
                  </ion-button>
                }
              </div>
            }

            @if (mode() === 'cancel') {
              <form class="panel" (submit)="$event.preventDefault(); submitCancel()">
                <label class="field">
                  <span>{{ t('agenda.cancel.reason') }}</span>
                  <textarea
                    rows="3"
                    [value]="reason()"
                    (input)="reason.set($any($event.target).value)"
                  ></textarea>
                </label>
                <div class="actions">
                  <ion-button type="submit" color="danger" [disabled]="!reason().trim() || busy()">
                    {{ t('agenda.cancel.submit') }}
                  </ion-button>
                  <ion-button fill="outline" (click)="mode.set('view')">{{
                    t('agenda.cancel.back')
                  }}</ion-button>
                </div>
              </form>
            }

            @if (mode() === 'reschedule') {
              <div class="panel">
                <label class="field">
                  <span>{{ t('agenda.create.date') }}</span>
                  <input
                    type="date"
                    [value]="date()"
                    (change)="chooseDate($any($event.target).value)"
                  />
                </label>
                <fieldset class="field">
                  <legend>{{ t('agenda.create.slot') }}</legend>
                  <app-slot-picker
                    [unitId]="a.unitId"
                    [clinicianId]="a.clinicianId"
                    [serviceId]="a.serviceId"
                    [date]="date()"
                    [selected]="newStart()"
                    [reloadKey]="reloadKey()"
                    (picked)="newStart.set($event)"
                    (loaded)="onLoaded($event)"
                  />
                </fieldset>
                <div class="actions">
                  <ion-button [disabled]="!newStart() || busy()" (click)="submitReschedule()">
                    {{ t('agenda.reschedule.submit') }}
                  </ion-button>
                  <ion-button fill="outline" (click)="mode.set('view')">{{
                    t('agenda.cancel.back')
                  }}</ion-button>
                </div>
              </div>
            }
          }
        </main></ion-content
      >
    </ng-container>
  `,
})
export class AppointmentDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly scheduling = inject(SchedulingService);
  private readonly session = inject(SessionStore);

  protected readonly appointment = signal<AppointmentResponse | null>(null);
  protected readonly zone = signal(FALLBACK_TIME_ZONE);
  protected readonly failed = signal(false);
  protected readonly busy = signal(false);
  protected readonly mode = signal<Mode>('view');
  protected readonly reason = signal('');
  protected readonly date = signal('');
  protected readonly newStart = signal<string | null>(null);
  protected readonly reloadKey = signal(0);
  protected readonly message = signal<string | null>(null);
  protected readonly messageTone = signal<'critical' | 'warning' | 'success'>('critical');

  protected readonly canWrite = computed(() => this.session.hasPermission('scheduling.write'));
  protected readonly canOpenRecord = computed(() =>
    this.session.hasPermission('medical-records.read'),
  );
  protected readonly actions = computed(() => availableActions(this.appointment()?.status ?? ''));
  protected readonly name = computed(() => patientName(this.appointment()!.patient));
  protected readonly tone = computed(() => statusTone(this.appointment()!.status));
  protected readonly statusLabel = computed(() => statusKey(this.appointment()!.status));
  protected readonly when = computed(() => {
    const a = this.appointment()!;
    const zone = this.zone();
    return `${formatDayLong(ymdInZone(a.startsAt, zone))}, ${timeInZone(a.startsAt, zone)}–${timeInZone(a.endsAt, zone)}`;
  });

  ngOnInit(): Promise<void> {
    return this.load();
  }

  private get id(): string {
    return this.route.snapshot.paramMap.get('id') ?? '';
  }

  private async load(): Promise<void> {
    const result = await this.scheduling.get(this.id);
    if (!result.ok) {
      this.failed.set(true);
      return;
    }
    this.zone.set(await this.scheduling.timeZoneOf(result.data.unitId));
    this.appointment.set(result.data);
    this.date.set(ymdInZone(result.data.startsAt, this.zone()));
  }

  protected async run(action: AppointmentAction): Promise<void> {
    if (action === 'cancel') return this.mode.set('cancel');
    if (action === 'reschedule') return this.mode.set('reschedule');
    const id = this.id;
    const call = {
      confirm: () => this.scheduling.confirm(id),
      complete: () => this.scheduling.complete(id),
      noShow: () => this.scheduling.noShow(id),
    }[action];
    await this.apply(call, `agenda.done.${action}`);
  }

  protected submitCancel(): Promise<void> {
    return this.apply(
      () => this.scheduling.cancel(this.id, this.reason().trim()),
      'agenda.done.cancel',
    );
  }

  protected submitReschedule(): Promise<void> {
    const a = this.appointment()!;
    return this.apply(
      () => this.scheduling.reschedule(a.id, this.newStart()!, a.clinicianId),
      'agenda.done.reschedule',
    );
  }

  protected chooseDate(value: string): void {
    if (parseYmd(value)) this.date.set(value);
    this.newStart.set(null);
  }

  protected onLoaded(free: string[]): void {
    const current = this.newStart();
    if (current && !free.includes(current)) this.newStart.set(null);
  }

  private async apply(
    call: () => Promise<Outcome<AppointmentResponse>>,
    doneKey: string,
  ): Promise<void> {
    this.busy.set(true);
    this.message.set(null);
    const result = await call();
    this.busy.set(false);
    if (result.ok) {
      this.appointment.set(result.data);
      this.mode.set('view');
      this.reason.set('');
      this.show(doneKey, 'success');
      return;
    }
    if (isConflict(result)) {
      // Overlap while rescheduling: fresh slots. Transition conflict: fresh appointment.
      if (this.mode() === 'reschedule') {
        this.newStart.set(null);
        this.reloadKey.update((v) => v + 1);
        this.show('agenda.create.conflict', 'warning');
      } else {
        this.mode.set('view');
        await this.load();
        this.show('agenda.detail.conflict', 'warning');
      }
    } else {
      this.show('agenda.detail.actionFailed', 'critical');
    }
  }

  private show(key: string, tone: 'critical' | 'warning' | 'success'): void {
    this.messageTone.set(tone);
    this.message.set(key);
  }
}
