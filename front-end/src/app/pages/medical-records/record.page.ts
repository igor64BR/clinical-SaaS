import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type {
  ClinicalAlert,
  EvolutionResponse,
  MedicalRecordResponse,
} from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { AnamnesisSummary } from './anamnesis-summary.component';
import { MedicalRecordsNoAccess } from './medical-records-no-access.component';
import { failureOf, READ_PERMISSION, type LoadFailure } from './medical-records-rules';
import { MedicalRecordsService } from './medical-records.service';
import { UnitClock } from './unit-clock';

/** Medical record: alerts first, current anamnesis summary, then evolutions (newest first). */
@Component({
  selector: 'app-medical-record',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonButton,
    AppAlertBanner,
    AppEmptyState,
    AppErrorState,
    AppIcon,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    AnamnesisSummary,
    MedicalRecordsNoAccess,
  ],
  styleUrl: './record.styles.scss',
  template: `
    <ng-container *transloco="let t">
      @if (!canRead() || failure() === 'no-access') {
        <app-medical-records-no-access />
      } @else {
        <app-inner-header
          [title]="record()?.patientName ?? t('medicalRecords.title')"
          [backLink]="'/app/pacientes/' + id()"
        />
        @switch (state()) {
          @case ('loading') {
            <app-skeleton-list [rows]="4" />
          }
          @case ('not-found') {
            <app-alert-banner
              tone="warning"
              [title]="t('medicalRecords.notFound.title')"
              [body]="t('medicalRecords.notFound.message')"
            />
          }
          @case ('error') {
            <app-error-state [title]="t('medicalRecords.loadFailed')" (retry)="reload()" />
          }
          @default {
            @let r = record()!;
            @if (r.alerts.length) {
              <app-alert-banner tone="critical" [title]="t('medicalRecords.alerts.title')">
                <ul class="alerts">
                  @for (alert of r.alerts; track $index) {
                    <li>
                      <strong>{{ alertLabel(alert) }}</strong>{{
                        alert.value ? ': ' + alert.value : ''
                      }}
                    </li>
                  }
                </ul>
              </app-alert-banner>
            }

            <section class="block" [attr.aria-label]="t('medicalRecords.anamnesis.title')">
              <div class="head">
                <h2>{{ t('medicalRecords.anamnesis.title') }}</h2>
                <ion-button size="small" fill="outline" routerLink="anamnese">
                  {{
                    t(
                      r.anamnesis
                        ? 'medicalRecords.anamnesis.update'
                        : 'medicalRecords.anamnesis.fill'
                    )
                  }}
                </ion-button>
              </div>
              @if (r.anamnesis; as a) {
                <p class="meta">
                  {{
                    t('medicalRecords.anamnesis.version', {
                      version: a.version,
                      date: clock.at(a.createdAt, a.unitId),
                    })
                  }}
                </p>
                <app-anamnesis-summary [answers]="a.answers" />
              } @else {
                <p class="meta">{{ t('medicalRecords.anamnesis.none') }}</p>
              }
            </section>

            <section class="block" [attr.aria-label]="t('medicalRecords.evolutions.title')">
              <div class="head">
                <h2>{{ t('medicalRecords.evolutions.title') }}</h2>
                <ion-button size="small" [routerLink]="newLink()" [queryParams]="newParams()">
                  <app-icon slot="start" name="plus" />
                  {{ t('medicalRecords.evolutions.new') }}
                </ion-button>
              </div>
              @if (!evolutions().length) {
                <app-empty-state
                  icon="file-text"
                  [title]="t('medicalRecords.evolutions.empty')"
                  [description]="t('medicalRecords.evolutions.emptyHint')"
                />
              } @else {
                <ul class="cards">
                  @for (e of evolutions(); track e.id) {
                    <li>
                      <a class="card" [routerLink]="['evolucoes', e.id]">
                        <span class="card__meta">
                          <strong>{{ e.authorName }}</strong>
                          · {{ clock.unitName(e.unitId) }} · {{ clock.at(e.createdAt, e.unitId) }}
                        </span>
                        <span class="card__text">{{ e.text }}</span>
                        @if (e.addenda.length) {
                          <app-status-badge tone="info" [label]="addendaLabel(e.addenda.length)" />
                        }
                      </a>
                    </li>
                  }
                </ul>
                @if (hasMore()) {
                  <div class="more">
                    <ion-button
                      fill="outline"
                      size="small"
                      [disabled]="loadingMore()"
                      (click)="loadMore()"
                    >
                      {{
                        t(
                          loadingMore()
                            ? 'medicalRecords.evolutions.loadingMore'
                            : 'medicalRecords.evolutions.more'
                        )
                      }}
                    </ion-button>
                  </div>
                }
              }
            </section>
          }
        }
      }
    </ng-container>
  `,
})
export class MedicalRecordPage {
  readonly id = input.required<string>();
  /** Set when coming from an appointment: forwarded to the new evolution form. */
  readonly appointmentId = input<string>();

  private readonly service = inject(MedicalRecordsService);
  private readonly session = inject(SessionStore);
  private readonly transloco = inject(TranslocoService);
  protected readonly clock = new UnitClock();

  protected readonly record = signal<MedicalRecordResponse | null>(null);
  protected readonly extra = signal<EvolutionResponse[]>([]);
  protected readonly total = signal(0);
  protected readonly failure = signal<LoadFailure | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadingMore = signal(false);
  private page = 1;

  protected readonly canRead = computed(() => this.session.permissions().has(READ_PERMISSION));
  protected readonly state = computed<'loading' | 'not-found' | 'error' | 'ready'>(() =>
    this.loading()
      ? 'loading'
      : this.failure() === 'not-found'
        ? 'not-found'
        : this.failure() === 'error' || !this.record()
          ? 'error'
          : 'ready',
  );
  protected readonly evolutions = computed(() => [
    ...(this.record()?.evolutions.items ?? []),
    ...this.extra(),
  ]);
  protected readonly hasMore = computed(() => this.evolutions().length < this.total());
  protected readonly newLink = computed(() => [
    '/app/pacientes',
    this.id(),
    'prontuario',
    'evolucoes',
    'nova',
  ]);
  protected readonly newParams = computed(() =>
    this.appointmentId() ? { appointmentId: this.appointmentId() } : {},
  );

  constructor() {
    effect(() => {
      const id = this.id();
      this.session.activeUnit(); // changing unit reloads: scope may differ
      if (!this.canRead()) return;
      untracked(() => void this.load(id));
    });
  }

  reload(): void {
    void this.load(this.id());
  }

  protected alertLabel(alert: ClinicalAlert): string {
    return alert.source === 'anamnesis'
      ? this.transloco.translate(`medicalRecords.anamnesis.fields.${alert.key}`)
      : this.transloco.translate('medicalRecords.alerts.note');
  }

  protected addendaLabel(count: number): string {
    return this.transloco.translate(
      count === 1
        ? 'medicalRecords.evolutions.addendaOne'
        : 'medicalRecords.evolutions.addendaMany',
      { count },
    );
  }

  protected async loadMore(): Promise<void> {
    if (this.loadingMore()) return;
    this.loadingMore.set(true);
    const id = this.id();
    const result = await this.service.evolutions(id, this.page + 1);
    this.loadingMore.set(false);
    if (id !== this.id() || !result.ok) return;
    this.page += 1;
    this.extra.update((rows) => [...rows, ...result.data.items]);
    this.total.set(Number(result.data.total));
    await this.clock.load(result.data.items.map((e) => e.unitId));
  }

  private async load(id: string): Promise<void> {
    this.loading.set(true);
    const result = await this.service.record(id);
    if (id !== this.id()) return;
    this.page = 1;
    this.extra.set([]);
    if (result.ok) {
      this.record.set(result.data);
      this.total.set(Number(result.data.evolutions.total));
      this.failure.set(null);
      const units = result.data.evolutions.items.map((e) => e.unitId);
      if (result.data.anamnesis) units.push(result.data.anamnesis.unitId);
      await this.clock.load(units);
    } else {
      this.record.set(null);
      this.failure.set(failureOf(result.status));
    }
    this.loading.set(false);
  }
}
