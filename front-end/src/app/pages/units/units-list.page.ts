import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonBadge } from '@ionic/angular/ion-badge';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonIcon } from '@ionic/angular/ion-icon';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { IonSpinner } from '@ionic/angular/ion-spinner';
import type { ViewWillEnter } from '@ionic/angular';
import { TranslocoDirective } from '@jsverse/transloco';
import { getApiUnits } from '../../api/generated/sdk.gen';
import type { UnitResponse } from '../../api/generated/types.gen';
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
    IonList,
    IonItem,
    IonLabel,
    IonBadge,
    IonButton,
    IonIcon,
    IonSpinner,
  ],
  styles: `
    .page {
      max-width: 960px;
      margin: 0 auto;
      padding: 16px;
    }
    .head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
    }
    h1 {
      font-size: 1.375rem;
      margin: 8px 0;
    }
    .empty {
      text-align: center;
      padding: 32px 0;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="page">
          <div class="head">
            <h1>{{ t('units.title') }}</h1>
            <ion-button *hasPermission="'units.manage'" routerLink="/app/unidades/nova">
              <ion-icon slot="start" name="add-outline" aria-hidden="true" />
              {{ t('units.new') }}
            </ion-button>
          </div>

          @if (loading()) {
            <ion-spinner name="crescent" [attr.aria-label]="t('common.loading')" />
          } @else if (failed()) {
            <p role="alert">{{ t('units.loadFailed') }}</p>
          } @else if (units().length === 0) {
            <div class="empty">
              <p>{{ t('units.empty') }}</p>
            </div>
          } @else {
            <ion-list lines="full">
              @for (unit of units(); track unit.id) {
                <ion-item [routerLink]="['/app/unidades', unit.id]" [detail]="true">
                  <ion-label>
                    <h2>{{ unit.name }}</h2>
                    <p>{{ unit.city }}/{{ unit.state }}</p>
                  </ion-label>
                  @if (!unit.isActive) {
                    <ion-badge slot="end" color="medium">{{ t('units.inactive') }}</ion-badge>
                  }
                </ion-item>
              }
            </ion-list>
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
    const { data } = await getApiUnits();
    this.failed.set(!data);
    this.units.set(data ?? []);
    this.loading.set(false);
  }
}
