import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AlertController } from '@ionic/angular/alert-controller';
import { IonButton } from '@ionic/angular/ion-button';
import { IonButtons } from '@ionic/angular/ion-buttons';
import { IonContent } from '@ionic/angular/ion-content';
import { IonFooter } from '@ionic/angular/ion-footer';
import { IonHeader } from '@ionic/angular/ion-header';
import { IonIcon } from '@ionic/angular/ion-icon';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { IonListHeader } from '@ionic/angular/ion-list-header';
import { IonMenu } from '@ionic/angular/ion-menu';
import { IonModal } from '@ionic/angular/ion-modal';
import { IonPopover } from '@ionic/angular/ion-popover';
import { IonRouterOutlet } from '@ionic/angular/ion-router-outlet';
import { IonSplitPane } from '@ionic/angular/ion-split-pane';
import { IonTabBar } from '@ionic/angular/ion-tab-bar';
import { IonTabButton } from '@ionic/angular/ion-tab-button';
import { IonTitle } from '@ionic/angular/ion-title';
import { IonToolbar } from '@ionic/angular/ion-toolbar';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { filter, map } from 'rxjs';
import { toSignal } from '@angular/core/rxjs-interop';
import { registerShellIcons } from '../core/navigation/icons';
import { layoutFor, type NavDestination } from '../core/navigation/nav-destinations';
import { Viewport } from '../core/navigation/viewport';
import { SessionStore } from '../core/session/session.store';

/** D-64 shell: tabs below 992 px (4 + Mais), side menu from 992 px. Destinations follow /me/context. */
@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    NgTemplateOutlet,
    RouterLink,
    RouterLinkActive,
    TranslocoDirective,
    IonSplitPane,
    IonMenu,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonButton,
    IonIcon,
    IonContent,
    IonList,
    IonListHeader,
    IonItem,
    IonLabel,
    IonRouterOutlet,
    IonFooter,
    IonTabBar,
    IonTabButton,
    IonModal,
    IonPopover,
  ],
  styles: `
    #main {
      display: flex;
      flex-direction: column;
    }
    .outlet {
      position: relative;
      flex: 1;
    }
    .unit-button {
      text-transform: none;
      max-width: 50vw;
    }
    .unit-button span {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .org {
      font-size: 0.875rem;
      font-weight: 600;
    }
    .active-link {
      --color: var(--ion-color-primary);
      font-weight: 600;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-split-pane contentId="main" when="lg">
        <ion-menu contentId="main" menuId="nav" [disabled]="!viewport.desktop()">
          <ion-header>
            <ion-toolbar>
              <ion-title>{{ t('app.name') }}</ion-title>
            </ion-toolbar>
          </ion-header>
          <ion-content>
            <nav [attr.aria-label]="t('shell.navigation')">
              <ion-list lines="none">
                @for (dest of layout().all; track dest.id) {
                  <ion-item
                    button
                    [routerLink]="['/app', dest.path]"
                    routerLinkActive="active-link"
                    [detail]="false"
                  >
                    <ion-icon slot="start" [name]="dest.icon" aria-hidden="true" />
                    <ion-label>{{ t(dest.label) }}</ion-label>
                  </ion-item>
                }
              </ion-list>
            </nav>
          </ion-content>
        </ion-menu>

        <div class="ion-page" id="main">
          <ion-header>
            <ion-toolbar>
              <ion-title>
                <span class="org">{{ organizationName() ?? t('app.name') }}</span>
              </ion-title>
              <ion-buttons slot="end">
                @if (session.activeUnit(); as unit) {
                  <ion-button
                    class="unit-button"
                    [attr.aria-label]="t('shell.unitButton', { unit: unit.name })"
                    [disabled]="switchableUnits().length < 2"
                    (click)="openUnits($event)"
                  >
                    <span>{{ unit.name }}</span>
                    @if (switchableUnits().length > 1) {
                      <ion-icon slot="end" name="chevron-down-outline" aria-hidden="true" />
                    }
                  </ion-button>
                }
                <ion-button [attr.aria-label]="t('shell.account')" (click)="openAccount($event)">
                  <ion-icon slot="icon-only" name="person-circle-outline" aria-hidden="true" />
                </ion-button>
              </ion-buttons>
            </ion-toolbar>
          </ion-header>

          <ion-router-outlet class="outlet" />

          @if (!viewport.desktop() && layout().all.length > 0) {
            <ion-footer>
              <ion-tab-bar [selectedTab]="selectedTab()" [attr.aria-label]="t('shell.navigation')">
                @for (dest of layout().tabs; track dest.id) {
                  <ion-tab-button [tab]="dest.id" (click)="go(dest.path)">
                    <ion-icon [name]="dest.icon" aria-hidden="true" />
                    <ion-label>{{ t(dest.label) }}</ion-label>
                  </ion-tab-button>
                }
                @if (layout().more.length > 0) {
                  <ion-tab-button tab="mais" (click)="go('mais')">
                    <ion-icon name="ellipsis-horizontal-outline" aria-hidden="true" />
                    <ion-label>{{ t('nav.mais') }}</ion-label>
                  </ion-tab-button>
                }
              </ion-tab-bar>
            </ion-footer>
          }
        </div>
      </ion-split-pane>

      <ion-modal
        [isOpen]="unitsOpen() && !viewport.desktop()"
        [breakpoints]="[0, 0.6, 1]"
        [initialBreakpoint]="0.6"
        (didDismiss)="unitsOpen.set(false)"
      >
        <ng-template>
          <ion-content>
            <ng-container *ngTemplateOutlet="unitList" />
          </ion-content>
        </ng-template>
      </ion-modal>
      <ion-popover
        [isOpen]="unitsOpen() && viewport.desktop()"
        [event]="popoverEvent()"
        (didDismiss)="unitsOpen.set(false)"
      >
        <ng-template>
          <ng-container *ngTemplateOutlet="unitList" />
        </ng-template>
      </ion-popover>

      <ng-template #unitList>
        <ion-list>
          <ion-list-header>
            <ion-label>{{ t('shell.switchUnit') }}</ion-label>
          </ion-list-header>
          @for (unit of switchableUnits(); track unit.id) {
            <ion-item button [detail]="false" (click)="switchUnit(unit.id)">
              <ion-label>
                {{ unit.name }}
                @if (unit.id === session.activeUnit()?.id) {
                  <p>{{ t('shell.currentUnit', { roles: rolesLabel() }) }}</p>
                }
              </ion-label>
            </ion-item>
          }
        </ion-list>
      </ng-template>

      <ion-popover
        [isOpen]="accountOpen()"
        [event]="popoverEvent()"
        (didDismiss)="accountOpen.set(false)"
      >
        <ng-template>
          <ion-list>
            <ion-list-header>
              <ion-label>{{ session.context()?.user?.name }}</ion-label>
            </ion-list-header>
            @if (session.organizations().length > 1) {
              <ion-item button [detail]="false" (click)="changeOrganization()">
                <ion-label>{{ t('shell.changeOrganization') }}</ion-label>
              </ion-item>
            }
            <ion-item button [detail]="false" (click)="signOut()">
              <ion-label>{{ t('shell.signOut') }}</ion-label>
            </ion-item>
            <ion-item button [detail]="false" (click)="signOutEverywhere()">
              <ion-label color="danger">{{ t('shell.signOutAll') }}</ion-label>
            </ion-item>
          </ion-list>
        </ng-template>
      </ion-popover>
    </ng-container>
  `,
})
export class ShellComponent {
  readonly session = inject(SessionStore);
  readonly viewport = inject(Viewport);
  private readonly router = inject(Router);
  private readonly alerts = inject(AlertController);
  private readonly transloco = inject(TranslocoService);

  readonly layout = computed(() => layoutFor(this.session.context()));
  readonly organizationName = computed(() => this.session.context()?.organization?.name ?? null);
  readonly switchableUnits = computed(() =>
    (this.session.context()?.units ?? []).filter((u) => u.isActive),
  );
  readonly rolesLabel = computed(() =>
    this.session
      .roles()
      .map((role) => this.transloco.translate(`roles.${role}`))
      .join(', '),
  );
  readonly unitsOpen = signal(false);
  readonly accountOpen = signal(false);
  readonly popoverEvent = signal<Event | undefined>(undefined);

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  readonly selectedTab = computed(() => {
    const segment = this.url().split('?')[0].split('/')[2] ?? '';
    const isTab = this.layout().tabs.some((d: NavDestination) => d.path === segment);
    return isTab ? segment : this.layout().more.length > 0 ? 'mais' : undefined;
  });

  constructor() {
    registerShellIcons();
  }

  go(path: string): void {
    void this.router.navigate(['/app', path]);
  }

  openUnits(event: Event): void {
    this.popoverEvent.set(event);
    this.unitsOpen.set(true);
  }

  openAccount(event: Event): void {
    this.popoverEvent.set(event);
    this.accountOpen.set(true);
  }

  async switchUnit(unitId: string): Promise<void> {
    this.unitsOpen.set(false);
    if (unitId === this.session.activeUnit()?.id) return;
    if (await this.session.switchUnit(unitId)) {
      await this.router.navigate(['/app']);
    }
  }

  async changeOrganization(): Promise<void> {
    this.accountOpen.set(false);
    await this.router.navigate(['/organizacao']);
  }

  async signOut(): Promise<void> {
    this.accountOpen.set(false);
    await this.session.logout();
    await this.router.navigate(['/entrar']);
  }

  async signOutEverywhere(): Promise<void> {
    this.accountOpen.set(false);
    const t = (key: string) => this.transloco.translate(key);
    const alert = await this.alerts.create({
      header: t('shell.signOutAllTitle'),
      message: t('shell.signOutAllMessage'),
      buttons: [
        { text: t('common.cancel'), role: 'cancel' },
        { text: t('shell.signOutAllConfirm'), role: 'confirm' },
      ],
    });
    await alert.present();
    const { role } = await alert.onDidDismiss();
    if (role !== 'confirm') return;
    await this.session.logoutAll();
    await this.router.navigate(['/entrar']);
  }
}
