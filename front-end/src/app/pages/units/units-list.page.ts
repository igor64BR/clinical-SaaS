import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import type { ViewWillEnter } from '@ionic/angular';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { getApiUnits } from '../../api/generated/sdk.gen';
import type { UnitResponse } from '../../api/generated/types.gen';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';
import {
  AppDataTable,
  type DataTableColumn,
  type DataTableState,
} from '../../ui/data-table/data-table.component';
import { AppIcon } from '../../ui/icon/icon.component';

/** W-ORG-01: units of the organization. */
@Component({
  selector: 'app-units-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    HasPermissionDirective,
    IonContent,
    IonButton,
    AppIcon,
    AppDataTable,
  ],
  styles: `
    .head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
      margin-bottom: var(--app-space-4);
    }
    .head {
      flex-wrap: wrap;
    }
    .head__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--app-space-2);
    }
    .head .app-page__title {
      margin: 0;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page">
          <div class="head">
            <h1 class="app-page__title">{{ t('units.title') }}</h1>
            <div class="head__actions" *hasPermission="'units.manage'">
              <ion-button
                fill="outline"
                data-testid="public-link-entry"
                routerLink="/app/unidades/pagina-publica"
              >
                <app-icon slot="start" name="qr-code" />
                {{ t('publicLink.entry') }}
              </ion-button>
              <ion-button routerLink="/app/unidades/nova">
                <app-icon slot="start" name="plus" />
                {{ t('units.new') }}
              </ion-button>
            </div>
          </div>

          <app-data-table
            [columns]="columns()"
            [rows]="units()"
            [rowKey]="rowKey"
            [state]="tableState()"
            [caption]="t('units.title')"
            [emptyTitle]="t('units.empty')"
            [emptyDescription]="t('units.emptyHint')"
            [skeletonRows]="4"
            (rowActivate)="open($event)"
            (retry)="load()"
          />
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class UnitsListPage implements ViewWillEnter {
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);

  readonly units = signal<UnitResponse[]>([]);
  readonly loading = signal(true);
  readonly failed = signal(false);

  readonly rowKey = (unit: UnitResponse) => unit.id;
  readonly tableState = computed<DataTableState>(() =>
    this.loading()
      ? 'loading'
      : this.failed()
        ? 'error'
        : this.units().length === 0
          ? 'empty'
          : 'ready',
  );
  readonly columns = computed<DataTableColumn<UnitResponse>[]>(() => {
    const t = (key: string) => this.transloco.translate(key);
    return [
      { key: 'name', header: t('units.columns.name'), primary: true },
      { key: 'city', header: t('units.columns.city'), render: (u) => `${u.city}/${u.state}` },
      {
        key: 'isActive',
        header: t('units.columns.status'),
        badge: (u) =>
          u.isActive
            ? { tone: 'success', label: t('units.active') }
            : { tone: 'neutral', label: t('units.inactive') },
      },
    ];
  });

  ionViewWillEnter(): void {
    void this.load();
  }

  open(unit: UnitResponse): void {
    void this.router.navigate(['/app/unidades', unit.id]);
  }

  async load(): Promise<void> {
    this.loading.set(true);
    const { data } = await getApiUnits();
    this.failed.set(!data);
    this.units.set(data ?? []);
    this.loading.set(false);
  }
}
