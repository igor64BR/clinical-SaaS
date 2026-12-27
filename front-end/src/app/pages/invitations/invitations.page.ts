import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import type { ViewWillEnter } from '@ionic/angular';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { InvitationResponse } from '../../api/generated/types.gen';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppSegmented, type SegmentedOption } from '../../ui/segmented/segmented.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { InvitationCard } from './invitation-card.component';
import { INVITATION_STATUSES, type InvitationStatus } from './invitation-rules';
import { InvitationsService } from './invitations.service';

/** Admin list of team invitations, filtered by status. */
@Component({
  selector: 'app-invitations',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppEmptyState,
    AppErrorState,
    AppIcon,
    AppSegmented,
    AppSkeletonList,
    InvitationCard,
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
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
    }
    .head .app-page__title {
      margin: 0;
    }
    ul {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <div class="head">
            <h1 class="app-page__title">{{ t('nav.convites') }}</h1>
            <ion-button routerLink="/app/convites/novo">
              <app-icon slot="start" name="plus" />
              {{ t('invitations.new') }}
            </ion-button>
          </div>
          <app-segmented
            [options]="options()"
            [ariaLabel]="t('invitations.filter')"
            [value]="filter()"
            (valueChange)="filter.set($any($event))"
          />
          @switch (state()) {
            @case ('forbidden') {
              <app-empty-state
                icon="lock"
                [title]="t('forbidden.title')"
                [description]="t('forbidden.message')"
              />
            }
            @case ('error') {
              <app-error-state (retry)="load()" />
            }
            @case ('ready') {
              @if (visible().length === 0) {
                <app-empty-state
                  icon="mail"
                  [title]="t('invitations.emptyTitle.' + filter())"
                  [description]="t('invitations.emptyText')"
                />
              } @else {
                <ul>
                  @for (i of visible(); track i.id) {
                    <li>
                      <app-invitation-card
                        [invitation]="i"
                        [link]="true"
                        (activate)="open($event)"
                      />
                    </li>
                  }
                </ul>
              }
            }
            @default {
              <app-skeleton-list [rows]="3" />
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class InvitationsPage implements ViewWillEnter {
  private readonly invitations = inject(InvitationsService);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);

  readonly filter = signal<InvitationStatus>('pending');
  readonly items = signal<InvitationResponse[]>([]);
  readonly state = signal<'loading' | 'ready' | 'error' | 'forbidden'>('loading');
  readonly visible = computed(() => this.items().filter((i) => i.status === this.filter()));

  protected readonly options = (): SegmentedOption[] =>
    INVITATION_STATUSES.map((value) => ({
      value,
      label: this.transloco.translate(`invitations.filters.${value}`),
    }));

  /** Ionic keeps the page alive under the detail: refresh on every visit. */
  ionViewWillEnter(): void {
    void this.load();
  }

  async load(): Promise<void> {
    if (this.items().length === 0) this.state.set('loading');
    const result = await this.invitations.list();
    if (result.ok) {
      this.items.set(result.data);
      this.state.set('ready');
    } else {
      this.state.set(result.status === 403 ? 'forbidden' : 'error');
    }
  }

  protected open(invitation: InvitationResponse): void {
    void this.router.navigate(['/app/convites', invitation.id]);
  }
}
