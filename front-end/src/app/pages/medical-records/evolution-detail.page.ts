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
import { TranslocoDirective } from '@jsverse/transloco';
import type { EvolutionResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AddendumForm, type AddendumDraft } from './addendum-form.component';
import { MedicalRecordsNoAccess } from './medical-records-no-access.component';
import {
  canAddAddendum,
  failureOf,
  READ_PERMISSION,
  type LoadFailure,
} from './medical-records-rules';
import { MedicalRecordsService } from './medical-records.service';
import { UnitClock } from './unit-clock';

/** One evolution with its addenda in order. Only the author can add an addendum. */
@Component({
  selector: 'app-evolution-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonButton,
    AddendumForm,
    AppAlertBanner,
    AppErrorState,
    AppInnerHeader,
    AppSkeletonList,
    MedicalRecordsNoAccess,
  ],
  styleUrl: './record.styles.scss',
  styles: `
    .text {
      margin: 0 0 var(--app-space-4);
      white-space: pre-wrap;
      overflow-wrap: anywhere;
    }
    ol {
      display: grid;
      gap: var(--app-space-3);
      margin: 0 0 var(--app-space-4);
      padding: 0;
      list-style: none;
    }
    .addendum {
      padding: var(--app-space-3);
      border-left: 3px solid var(--app-color-accent);
      border-radius: var(--app-radius-sm);
      background: var(--app-color-primary-subtle);
      overflow-wrap: anywhere;
    }
    .addendum p {
      margin: var(--app-space-1) 0 0;
      white-space: pre-wrap;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      @if (!canRead() || failure() === 'no-access') {
        <app-medical-records-no-access />
      } @else {
        <app-inner-header
          [title]="t('medicalRecords.detail.title')"
          [backLink]="'/app/pacientes/' + id() + '/prontuario'"
        />
        @if (loading()) {
          <app-skeleton-list [rows]="3" />
        } @else if (failure() === 'not-found') {
          <app-alert-banner tone="warning" [title]="t('medicalRecords.detail.notFound')" />
        } @else if (failure() || !evolution()) {
          <app-error-state [title]="t('medicalRecords.detail.loadFailed')" (retry)="reload()" />
        } @else {
          @let e = evolution()!;
          <p class="meta">
            <strong>{{ e.authorName }}</strong>
            · {{ clock.unitName(e.unitId) }} · {{ clock.at(e.createdAt, e.unitId) }}
          </p>
          @if (e.appointmentId) {
            <a class="link" [routerLink]="['/app/agenda', e.appointmentId]">
              {{ t('medicalRecords.detail.linkedAppointment') }}:
              {{ t('medicalRecords.detail.openAppointment') }}
            </a>
          }
          <p class="text">{{ e.text }}</p>

          <h2>{{ t('medicalRecords.detail.addenda') }}</h2>
          @if (!e.addenda.length) {
            <p class="meta">{{ t('medicalRecords.detail.noAddenda') }}</p>
          } @else {
            <ol>
              @for (a of e.addenda; track a.id) {
                <li class="addendum">
                  <p class="meta">
                    <strong>{{ a.authorName }}</strong> · {{ clock.at(a.createdAt, a.unitId) }}
                  </p>
                  <p>
                    <strong>{{ t('medicalRecords.detail.reason') }}:</strong> {{ a.reason }}
                  </p>
                  <p>{{ a.text }}</p>
                </li>
              }
            </ol>
          }

          @if (isAuthor()) {
            @if (adding()) {
              <app-addendum-form
                [busy]="busy()"
                [failed]="addendumFailed()"
                (submitted)="saveAddendum($event)"
                (cancelled)="adding.set(false)"
              />
            } @else {
              <ion-button fill="outline" (click)="adding.set(true)">
                {{ t('medicalRecords.addendum.add') }}
              </ion-button>
            }
          }
        }
      }
    </ng-container>
  `,
})
export class EvolutionDetailPage {
  readonly id = input.required<string>();
  readonly evolutionId = input.required<string>();

  private readonly service = inject(MedicalRecordsService);
  private readonly session = inject(SessionStore);
  protected readonly clock = new UnitClock();

  protected readonly evolution = signal<EvolutionResponse | null>(null);
  protected readonly failure = signal<LoadFailure | null>(null);
  protected readonly loading = signal(true);
  protected readonly adding = signal(false);
  protected readonly busy = signal(false);
  protected readonly addendumFailed = signal(false);

  protected readonly canRead = computed(() => this.session.permissions().has(READ_PERMISSION));
  protected readonly isAuthor = computed(() =>
    canAddAddendum(this.evolution()?.authorUserId ?? '', this.session.context()?.user.id),
  );

  constructor() {
    effect(() => {
      const id = this.id();
      const evolutionId = this.evolutionId();
      this.session.activeUnit();
      if (!this.canRead()) return;
      untracked(() => void this.load(id, evolutionId));
    });
  }

  reload(): void {
    void this.load(this.id(), this.evolutionId());
  }

  protected async saveAddendum(draft: AddendumDraft): Promise<void> {
    this.busy.set(true);
    this.addendumFailed.set(false);
    const result = await this.service.addAddendum(this.id(), this.evolutionId(), draft);
    this.busy.set(false);
    if (!result.ok) {
      if (result.status === 403) this.failure.set('no-access');
      else this.addendumFailed.set(true);
      return;
    }
    this.evolution.update((e) => (e ? { ...e, addenda: [...e.addenda, result.data] } : e));
    await this.clock.load([result.data.unitId]);
    this.adding.set(false);
  }

  private async load(id: string, evolutionId: string): Promise<void> {
    this.loading.set(true);
    const result = await this.service.evolution(id, evolutionId);
    if (id !== this.id() || evolutionId !== this.evolutionId()) return;
    if (result.ok) {
      this.evolution.set(result.data);
      this.failure.set(null);
      await this.clock.load([result.data.unitId, ...result.data.addenda.map((a) => a.unitId)]);
    } else {
      this.evolution.set(null);
      this.failure.set(failureOf(result.status));
    }
    this.loading.set(false);
  }
}
