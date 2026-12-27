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
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { SelfAppointmentResponse, SelfUnitOption } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import {
  FALLBACK_TIME_ZONE,
  formatDayShort,
  statusKey,
  statusTone,
  timeInZone,
  ymdInZone,
} from '../agenda/scheduling-rules';
import { formatPhone, isChangeable, past, telHref, upcoming } from './patient-scheduling-rules';
import { PatientSchedulingService, isNotice, isUnlinked } from './patient-scheduling.service';

type Status = 'loading' | 'ready' | 'error' | 'unlinked';
type Banner = 'cancelled' | 'rescheduled' | 'notice' | 'failed' | null;

/** Minhas consultas: the patient's own appointments, upcoming and past, with cancel and reschedule. No clinical data. */
@Component({
  selector: 'app-my-appointments',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
    AppStatusBadge,
  ],
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-4);
      max-width: 720px;
    }
    .head {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
    }
    .head .app-page__title,
    h2 {
      margin: 0;
    }
    h2 {
      font-size: var(--app-font-body);
      font-weight: 600;
    }
    ul {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    article {
      display: grid;
      gap: var(--app-space-2);
      padding: var(--app-space-4);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      color: var(--app-color-text);
      box-shadow: var(--app-shadow-floating);
    }
    .top {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: var(--app-space-2);
    }
    .when {
      margin: 0;
      font-weight: 600;
      font-variant-numeric: tabular-nums;
    }
    .contact {
      margin: 0;
      font-weight: 600;
    }
    .contact a {
      color: var(--app-color-text);
      text-decoration: underline;
      display: inline-block;
      min-height: 44px;
      line-height: 44px;
    }
    .meta {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--app-space-2);
    }
    .actions ion-button {
      margin: 0;
    }
    @media (width < 576px) {
      .actions ion-button {
        flex: 1 1 100%;
      }
    }
    .destructive {
      --color: var(--app-status-critical-fg);
      --border-color: var(--app-status-critical-border);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <div class="head">
            <h1 class="app-page__title">{{ t('patientScheduling.list.title') }}</h1>
            @if (status() === 'ready') {
              <ion-button routerLink="/app/agendar">{{
                t('patientScheduling.list.new')
              }}</ion-button>
            }
          </div>

          @if (banner(); as b) {
            @switch (b) {
              @case ('cancelled') {
                <app-alert-banner tone="success" [title]="t('patientScheduling.list.cancelled')" />
              }
              @case ('rescheduled') {
                <app-alert-banner
                  tone="success"
                  [title]="t('patientScheduling.list.rescheduled')"
                />
              }
              @case ('notice') {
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
              }
              @case ('failed') {
                <app-alert-banner tone="critical" [title]="t('patientScheduling.list.failed')" />
              }
            }
          }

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
              @if (!next().length && !before().length) {
                <app-empty-state
                  icon="calendar"
                  [title]="t('patientScheduling.list.emptyTitle')"
                  [description]="t('patientScheduling.list.emptyText')"
                  [actionLabel]="t('patientScheduling.list.new')"
                  (action)="goBook()"
                />
              }
              @if (next().length) {
                <section [attr.aria-label]="t('patientScheduling.list.next')">
                  <h2>{{ t('patientScheduling.list.next') }}</h2>
                  <ul>
                    @for (a of next(); track a.id) {
                      <li>
                        <article>
                          <div class="top">
                            <p class="when">{{ when(a) }}</p>
                            <app-status-badge [tone]="tone(a)" [label]="t(statusLabel(a))" />
                          </div>
                          <p class="meta">{{ a.serviceName }} · {{ details(a, t) }}</p>
                          @if (canChange(a)) {
                            <div class="actions">
                              <ion-button
                                fill="outline"
                                [routerLink]="['/app/minhas-consultas', a.id, 'remarcar']"
                              >
                                {{ t('patientScheduling.list.reschedule') }}
                              </ion-button>
                              <ion-button
                                fill="outline"
                                class="destructive"
                                [disabled]="busy()"
                                (click)="cancel(a)"
                              >
                                {{ t('patientScheduling.list.cancel') }}
                              </ion-button>
                            </div>
                          } @else {
                            <p class="meta">{{ t('patientScheduling.notice.inline') }}</p>
                            @if (a.unitPhone; as phone) {
                              <p class="contact">
                                {{ t('patientScheduling.notice.call') }}
                                <a [href]="telHref(phone)">{{ formatPhone(phone) }}</a>
                              </p>
                            }
                          }
                        </article>
                      </li>
                    }
                  </ul>
                </section>
              }
              @if (before().length) {
                <section [attr.aria-label]="t('patientScheduling.list.past')">
                  <h2>{{ t('patientScheduling.list.past') }}</h2>
                  <ul>
                    @for (a of before(); track a.id) {
                      <li>
                        <article>
                          <div class="top">
                            <p class="when">{{ when(a) }}</p>
                            <app-status-badge [tone]="tone(a)" [label]="t(statusLabel(a))" />
                          </div>
                          <p class="meta">{{ a.serviceName }} · {{ details(a, t) }}</p>
                        </article>
                      </li>
                    }
                  </ul>
                </section>
              }
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class MyAppointmentsPage implements OnInit {
  private readonly service = inject(PatientSchedulingService);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly transloco = inject(TranslocoService);
  private readonly router = inject(Router);

  protected readonly status = signal<Status>('loading');
  protected readonly banner = signal<Banner>(null);
  protected readonly busy = signal(false);
  private readonly all = signal<SelfAppointmentResponse[]>([]);
  private readonly units = signal<SelfUnitOption[]>([]);
  /** Appointments the back end refused to change (inside the notice): never offered again. */
  private readonly locked = signal<ReadonlySet<string>>(new Set());
  private readonly now = signal(new Date());
  protected readonly contactPhone = signal<string | null>(null);
  protected readonly telHref = telHref;
  protected readonly formatPhone = formatPhone;

  protected readonly next = computed(() => upcoming(this.all(), this.now()));
  protected readonly before = computed(() => past(this.all(), this.now()));

  private entered = false;

  ngOnInit(): Promise<void> {
    this.showFlash();
    return this.load();
  }

  /** Ionic keeps this page alive under the booking and reschedule pages: refresh when it comes back. */
  ionViewWillEnter(): void {
    if (this.entered) {
      this.showFlash();
      void this.load();
    }
    this.entered = true;
  }

  /** Set by the reschedule page, which navigates back here with router state. */
  private showFlash(): void {
    if ((history.state as { flash?: string } | null)?.flash === 'rescheduled')
      this.banner.set('rescheduled');
  }

  async load(): Promise<void> {
    if (this.status() !== 'ready') this.status.set('loading');
    const [list, options] = await Promise.all([
      this.service.appointments(),
      this.service.options(),
    ]);
    if (!list.ok) {
      this.status.set(isUnlinked(list) ? 'unlinked' : 'error');
      return;
    }
    this.units.set(options.ok ? options.data : []);
    this.all.set(list.data);
    this.now.set(new Date());
    this.status.set('ready');
  }

  protected goBook(): void {
    void this.router.navigateByUrl('/app/agendar');
  }

  protected canChange(a: SelfAppointmentResponse): boolean {
    return isChangeable(a, this.now()) && !this.locked().has(a.id);
  }

  protected tone(a: SelfAppointmentResponse) {
    return statusTone(a.status);
  }

  protected statusLabel(a: SelfAppointmentResponse): string {
    return statusKey(a.status);
  }

  private zoneOf(a: SelfAppointmentResponse): string {
    return this.units().find((u) => u.id === a.unitId)?.timeZone ?? FALLBACK_TIME_ZONE;
  }

  protected when(a: SelfAppointmentResponse): string {
    const zone = this.zoneOf(a);
    return `${formatDayShort(ymdInZone(a.startsAt, zone))} · ${timeInZone(a.startsAt, zone)}`;
  }

  protected details(
    a: SelfAppointmentResponse,
    t: (key: string, params?: object) => string,
  ): string {
    const unit = a.unitName ?? this.units().find((u) => u.id === a.unitId)?.name;
    const parts = [
      a.clinicianName ? t('patientScheduling.list.with', { name: a.clinicianName }) : '',
      unit ?? '',
    ].filter(Boolean);
    return parts.join(' · ');
  }

  protected async cancel(a: SelfAppointmentResponse): Promise<void> {
    const t = (key: string, params?: object) => this.transloco.translate(key, params);
    const ok = await this.confirmDialog.confirm({
      title: t('patientScheduling.cancel.title', { when: this.when(a) }),
      consequence: t('patientScheduling.cancel.consequence'),
      confirmLabel: t('patientScheduling.cancel.confirm'),
      cancelLabel: t('patientScheduling.cancel.keep'),
    });
    if (!ok) return;
    this.busy.set(true);
    const result = await this.service.cancel(a.id);
    this.busy.set(false);
    if (result.ok) {
      this.banner.set('cancelled');
      await this.load();
    } else if (isNotice(result)) {
      this.locked.update((set) => new Set(set).add(a.id));
      this.contactPhone.set(result.unitPhone ?? a.unitPhone ?? null);
      this.banner.set('notice');
    } else {
      this.banner.set('failed');
    }
  }
}
