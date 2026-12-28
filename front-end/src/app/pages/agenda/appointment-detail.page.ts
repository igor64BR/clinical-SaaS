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
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { AppointmentResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppActionBar } from '../../ui/action-bar/action-bar.component';
import { AppDateTimePicker } from '../../ui/date-time-picker/date-time-picker.component';
import { pickerLabels } from '../../ui/date-time-picker/picker-labels';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { Outcome } from '../patients/patients.service';
import { PaymentPanel } from '../payments/payment-panel.component';
import { SchedulingService, isConflict } from './scheduling.service';
import { SlotPicker } from './slot-picker.component';
import {
  AppointmentAction,
  FALLBACK_TIME_ZONE,
  availableActions,
  clinicalActions,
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
    AppActionBar,
    AppAlertBanner,
    AppDateTimePicker,
    AppIcon,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    PaymentPanel,
    SlotPicker,
  ],
  styleUrl: './agenda-form.styles.scss',
  styles: `
    .app-page {
      max-width: 560px;
    }
    .context {
      display: grid;
      gap: var(--app-space-1);
      margin-bottom: var(--app-space-5);
    }
    .context h2 {
      margin: 0;
      font-size: var(--app-font-title);
      font-weight: 600;
      overflow-wrap: anywhere;
    }
    .context p {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    .context app-status-badge {
      justify-self: start;
      margin-top: var(--app-space-2);
    }
    .links {
      display: grid;
      margin: 0 0 var(--app-space-4);
      padding: 0;
      list-style: none;
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .links li + li {
      border-top: 1px solid var(--app-color-border);
    }
    .links a {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-3);
      min-height: 48px;
      padding: 0 var(--app-space-3);
      color: inherit;
      text-decoration: none;
    }
    .links a:focus-visible {
      outline: var(--app-focus-ring);
      outline-offset: -2px;
    }
    .links app-icon {
      color: var(--app-color-text-muted);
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
          <app-inner-header [title]="t('agenda.detail.title')" [backLink]="backLink" />
          @if (message(); as text) {
            <app-alert-banner [tone]="messageTone()" [title]="t(text)" />
          }
          @if (failed()) {
            <app-alert-banner tone="critical" [title]="t('agenda.detail.loadFailed')" />
          } @else if (!appointment()) {
            <app-skeleton-list [rows]="4" />
          } @else {
            @let a = appointment()!;
            <section class="context" [attr.aria-label]="t('agenda.detail.context')">
              <h2>{{ name() }}</h2>
              <p>{{ whenDay() }}</p>
              <p>{{ whenTime() }}</p>
              <p>{{ a.serviceName }}</p>
              <app-status-badge [tone]="tone()" [label]="t(statusLabel())" />
              @if (a.cancelReason) {
                <p>{{ t('agenda.detail.reason') }}: {{ a.cancelReason }}</p>
              }
            </section>

            @if (mode() === 'view') {
              <app-payment-panel [appointmentId]="a.id" />
            }

            @if (mode() === 'view' && canOpenRecord()) {
              <ul class="links" [attr.aria-label]="t('agenda.detail.clinicalLinks')">
                <li>
                  <a
                    [routerLink]="['/app/pacientes', a.patient.id, 'prontuario']"
                    [queryParams]="{ appointmentId: a.id }"
                  >
                    {{ t('medicalRecords.open') }}
                    <app-icon name="chevron-right" />
                  </a>
                </li>
                <li>
                  <a
                    [routerLink]="[
                      '/app/pacientes',
                      a.patient.id,
                      'prontuario',
                      'evolucoes',
                      'nova',
                    ]"
                    [queryParams]="{ appointmentId: a.id }"
                  >
                    {{ t('agenda.detail.evolution') }}
                    <app-icon name="chevron-right" />
                  </a>
                </li>
              </ul>
            }

            @if (mode() === 'view' && secondary().length) {
              <div class="actions">
                @for (action of secondary(); track action) {
                  <ion-button fill="outline" [disabled]="busy()" (click)="run(action)">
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
                <div class="field">
                  <span id="resched-date">{{ t('agenda.create.date') }}</span>
                  <app-date-time-picker
                    dateOnly
                    [labels]="pickerLabels(t)"
                    [placeholder]="t('agenda.create.datePlaceholder')"
                    [ariaLabel]="t('agenda.create.date')"
                    [doneLabel]="t('common.done')"
                    [date]="date()"
                    (dateChange)="chooseDate($event ?? '')"
                  />
                </div>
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
      @if (mode() === 'view' && primary().length) {
        <app-action-bar [ariaLabel]="t('agenda.detail.actions')">
          @for (action of primary(); track action) {
            <ion-button
              [fill]="isMain(action) ? 'solid' : 'outline'"
              [class.btn-danger]="action === 'cancel'"
              [disabled]="busy()"
              (click)="run(action)"
            >
              {{ t('agenda.bar.' + action) }}
            </ion-button>
          }
        </app-action-bar>
      }
    </ng-container>
  `,
})
export class AppointmentDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  /** Opened from Minha agenda (data inherited from the parent route): back goes there. */
  protected readonly backLink = this.route.snapshot.data?.['mine']
    ? '/app/minha-agenda'
    : '/app/agenda';
  private readonly scheduling = inject(SchedulingService);
  private readonly session = inject(SessionStore);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly transloco = inject(TranslocoService);
  protected readonly pickerLabels = pickerLabels;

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
  private readonly actions = computed(() => availableActions(this.appointment()?.status ?? ''));
  /**
   * Bottom bar (W-CLI-02). Clinical role: Falta + Marcar realizada. Front desk: Confirmar,
   * Remarcar, Cancelar. Nothing without `scheduling.write`.
   */
  protected readonly primary = computed<AppointmentAction[]>(() => {
    if (!this.canWrite()) return [];
    const status = this.appointment()?.status ?? '';
    if (this.canOpenRecord()) return clinicalActions(status);
    return this.actions().filter((a) => a === 'confirm' || a === 'reschedule' || a === 'cancel');
  });
  /** Clinician reschedule/cancel stay available, one level down. */
  protected readonly secondary = computed<AppointmentAction[]>(() =>
    this.canWrite() && this.canOpenRecord()
      ? this.actions().filter((a) => a === 'reschedule' || a === 'cancel')
      : [],
  );
  protected readonly name = computed(() => patientName(this.appointment()!.patient));
  protected readonly tone = computed(() => statusTone(this.appointment()!.status));
  protected readonly statusLabel = computed(() => statusKey(this.appointment()!.status));
  protected readonly whenDay = computed(() => {
    const a = this.appointment()!;
    return formatDayLong(ymdInZone(a.startsAt, this.zone()));
  });
  protected readonly whenTime = computed(() => {
    const a = this.appointment()!;
    const zone = this.zone();
    return `${timeInZone(a.startsAt, zone)}–${timeInZone(a.endsAt, zone)}`;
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

  protected isMain(action: AppointmentAction): boolean {
    return action === 'confirm' || action === 'complete';
  }

  protected async run(action: AppointmentAction): Promise<void> {
    if (action === 'cancel') {
      const t = (key: string) => this.transloco.translate(key);
      const ok = await this.confirmDialog.confirm({
        title: t('agenda.cancel.confirmTitle'),
        consequence: t('agenda.cancel.confirmMessage'),
        confirmLabel: t('agenda.cancel.confirmAction'),
        cancelLabel: t('agenda.cancel.back'),
      });
      if (ok) this.mode.set('cancel');
      return;
    }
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
