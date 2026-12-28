import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { ViewWillEnter } from '@ionic/angular';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { PlatformService, type PlatformOverview } from './platform.service';

const CARDS = [
  'totalOrganizations',
  'activeOrganizations',
  'suspendedOrganizations',
  'activeUsers',
  'appointmentsThisMonth',
  'paymentsThisMonth',
] as const;

/** W-SUP-06 / D-SUP-03: counts of the platform. Never patient data. */
@Component({
  selector: 'app-platform-overview-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppIcon,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
  ],
  styleUrl: './platform-pages.scss',
  styles: `
    .cards {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    @media (width >= 992px) {
      .cards {
        grid-template-columns: repeat(3, minmax(0, 1fr));
        gap: var(--app-space-4);
      }
    }
    .card {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-1);
      padding: var(--app-space-4);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .card dt {
      order: 2;
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
    }
    .card dd {
      order: 1;
      margin: 0;
      font-size: 2rem;
      font-variant-numeric: tabular-nums;
      font-weight: 600;
      line-height: 1.2;
    }
    .card--wide {
      grid-column: 1 / -1;
    }
    @media (width >= 992px) {
      .card--wide {
        grid-column: auto;
      }
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page">
          <div class="app-page__head">
            <h1 class="app-page__title">{{ t('platform.overview.title') }}</h1>
            <ion-button routerLink="/app/organizacoes/nova">
              <app-icon slot="start" name="plus" />
              {{ t('platform.overview.newOrganization') }}
            </ion-button>
          </div>
          <p class="app-page__lead">{{ t('platform.overview.lead') }}</p>

          @if (failed()) {
            <app-error-state (retry)="load()" />
          } @else if (!data()) {
            <app-skeleton-list [rows]="5" />
          } @else if (empty()) {
            <app-empty-state
              [title]="t('platform.overview.emptyTitle')"
              [description]="t('platform.overview.emptyHint')"
            />
          } @else {
            <dl class="cards" [attr.aria-label]="t('platform.overview.region')">
              @for (card of cards(); track card.key) {
                <div class="card" [class.card--wide]="$last">
                  <dt>{{ t('platform.overview.cards.' + card.key) }}</dt>
                  <dd>{{ card.value }}</dd>
                </div>
              }
            </dl>
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class OverviewPage implements ViewWillEnter {
  private readonly platform = inject(PlatformService);
  private readonly router = inject(Router);

  readonly data = signal<PlatformOverview | null>(null);
  readonly failed = signal(false);

  readonly cards = computed(() => {
    const data = this.data();
    if (!data) return [];
    const format = new Intl.NumberFormat('pt-BR');
    const totals = {
      ...data,
      totalOrganizations: data.activeOrganizations + data.suspendedOrganizations,
    };
    return CARDS.map((key) => ({ key, value: format.format(totals[key]) }));
  });

  readonly empty = computed(() => {
    const data = this.data();
    return !!data && data.activeOrganizations + data.suspendedOrganizations === 0;
  });

  ionViewWillEnter(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.failed.set(false);
    const result = await this.platform.overview();
    if (result.ok) {
      this.data.set(result.data);
      return;
    }
    if (result.status === 403) void this.router.navigate(['/app/sem-permissao']);
    this.failed.set(true);
  }
}
