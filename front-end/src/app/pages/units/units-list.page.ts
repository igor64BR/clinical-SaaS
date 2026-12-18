import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonBadge } from '@ionic/angular/ion-badge';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import type { ViewWillEnter } from '@ionic/angular';
import { TranslocoDirective } from '@jsverse/transloco';
import { getApiUnits } from '../../api/generated/sdk.gen';
import type { UnitResponse } from '../../api/generated/types.gen';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';

/** W-ORG-01: units of the organization. */
@Component({
  selector: 'app-units-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    HasPermissionDirective,
    IonContent,
    IonBadge,
    IonButton,
    AppIcon,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
  ],
  styles: `
    .head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
      margin-bottom: var(--app-space-4);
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
    .unit-card {
      display: flex;
      align-items: center;
      gap: var(--app-space-3);
      min-height: 64px;
      padding: var(--app-space-3) var(--app-space-4);
      border: 1px solid var(--app-color-border-subtle);
      border-radius: var(--app-radius-md);
      background: var(--app-color-bg);
      color: var(--app-color-text);
      text-decoration: none;
    }
    .unit-card:hover {
      background: var(--app-color-surface);
    }
    .unit-card__text {
      display: grid;
      flex: 1;
      min-width: 0;
    }
    .unit-card__name {
      overflow: hidden;
      font-size: var(--app-font-body);
      font-weight: 600;
      text-overflow: ellipsis;
    }
    .unit-card__city {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
    }
    .unit-card app-icon {
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page">
          <div class="head">
            <h1 class="app-page__title">{{ t('units.title') }}</h1>
            <ion-button *hasPermission="'units.manage'" routerLink="/app/unidades/nova">
              <app-icon slot="start" name="plus" />
              {{ t('units.new') }}
            </ion-button>
          </div>

          @if (loading()) {
            <app-skeleton-list [rows]="4" />
          } @else if (failed()) {
            <app-error-state
              [title]="t('units.loadFailedTitle')"
              [description]="t('units.loadFailed')"
              (retry)="load()"
            />
          } @else if (units().length === 0) {
            <app-empty-state [title]="t('units.empty')" [description]="t('units.emptyHint')" />
          } @else {
            <ul>
              @for (unit of units(); track unit.id) {
                <li>
                  <a class="unit-card" [routerLink]="['/app/unidades', unit.id]">
                    <span class="unit-card__text">
                      <span class="unit-card__name">{{ unit.name }}</span>
                      <span class="unit-card__city">{{ unit.city }}/{{ unit.state }}</span>
                    </span>
                    @if (!unit.isActive) {
                      <ion-badge color="medium">{{ t('units.inactive') }}</ion-badge>
                    }
                    <app-icon name="chevron-right" />
                  </a>
                </li>
              }
            </ul>
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class UnitsListPage implements ViewWillEnter {
  readonly units = signal<UnitResponse[]>([]);
  readonly loading = signal(true);
  readonly failed = signal(false);

  ionViewWillEnter(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    const { data } = await getApiUnits();
    this.failed.set(!data);
    this.units.set(data ?? []);
    this.loading.set(false);
  }
}
