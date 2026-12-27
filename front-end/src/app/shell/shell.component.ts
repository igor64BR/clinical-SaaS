import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { NavController } from '@ionic/angular/nav-controller';
import { IonButton } from '@ionic/angular/ion-button';
import { IonButtons } from '@ionic/angular/ion-buttons';
import { IonContent } from '@ionic/angular/ion-content';
import { IonFooter } from '@ionic/angular/ion-footer';
import { IonHeader } from '@ionic/angular/ion-header';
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
import { layoutFor, type NavDestination } from '../core/navigation/nav-destinations';
import { Viewport } from '../core/navigation/viewport';
import { RegistryBlockService } from '../core/session/registry-block.service';
import { SessionStore } from '../core/session/session.store';
import { AppAlertBanner } from '../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../ui/confirm-dialog/confirm-dialog.service';
import { AppIcon } from '../ui/icon/icon.component';
import { NotificationBell } from '../core/notifications/notification-bell.component';
import { RealtimeService } from '../core/realtime/realtime.service';

/**
 * D-64 shell. Below lg: bottom bar, no top toolbar (slim context row, title in the content).
 * lg+: side menu and a flat top bar. Destinations follow /me/context.
 */
@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    NgTemplateOutlet,
    RouterLink,
    RouterLinkActive,
    TranslocoDirective,
    AppAlertBanner,
    IonSplitPane,
    IonMenu,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonButton,
    AppIcon,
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
    NotificationBell,
  ],
  styles: `
    #main {
      display: flex;
      flex-direction: column;
    }
    .registry-block {
      display: block;
      margin: var(--app-space-2) var(--app-space-4) 0;
    }
    .outlet {
      position: relative;
      flex: 1;
    }
    ion-menu {
      --background: var(--app-color-surface);
      --border: 1px solid var(--app-color-border);
    }
    .brand {
      padding: var(--app-space-5) var(--app-space-5) var(--app-space-3);
      font-size: var(--app-font-body);
      font-weight: 600;
      color: var(--app-color-text);
    }
    nav ion-list {
      padding: 0;
    }
    nav ion-item {
      --background: transparent;
      --border-width: 0;
      --inner-padding-end: var(--app-space-3);
      --padding-start: var(--app-space-3);
      --min-height: var(--app-row-height);

      border-inline-start: 2px solid transparent;
      border-radius: 0;
      font-weight: 500;
    }
    nav ion-item app-icon {
      margin-inline-end: var(--app-space-3);
    }
    /* Active destination: 2 px bar on the start edge + primary-subtle, brand color text. No pill. */
    nav ion-item.active-link {
      --background: var(--app-color-primary-subtle);
      --color: var(--app-color-accent);

      border-inline-start-color: var(--app-color-accent);
      font-weight: 600;
    }
    .topbar {
      border-bottom: 1px solid transparent;
      transition: border-color var(--app-motion-micro) var(--app-ease);
    }
    .topbar.scrolled {
      border-bottom-color: var(--app-color-border);
    }
    .topbar ion-title {
      position: static;
      overflow: visible;
      white-space: normal;
      padding: 0;
      text-align: start;
      transform: none;
    }
    .topbar ion-toolbar {
      --border-width: 0;
      --min-height: 56px;
      --padding-start: var(--app-space-5);
      --padding-end: var(--app-space-4);
    }
    .context-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
      padding: var(--app-space-1) var(--app-space-2) 0 var(--app-space-4);
    }
    /* The unit button shrinks with an ellipsis instead of pushing the org name down to a few letters. */
    .unit-button {
      flex: 0 1 auto;
      min-width: 0;
      text-transform: none;
    }
    .unit-button span {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    /* One line; a long name ends in an ellipsis and the full name stays in title/aria. */
    .org {
      flex: 1 1 0;
      min-width: min(6rem, 30%);
      overflow: hidden;
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
      font-weight: 500;
      line-height: var(--app-line-small);
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .destructive {
      color: var(--app-status-critical-fg);
    }
    .context-actions {
      display: flex;
      flex: 0 1 auto;
      min-width: 0;
      align-items: center;
    }
    .context-actions app-notification-bell,
    .context-actions .account-button {
      flex-shrink: 0;
    }
    ion-footer {
      border-top: 1px solid var(--app-color-border);
    }
    /* Equal-width tabs, 2 px indicator on top of the active one (same vocabulary as the side menu). */
    ion-tab-bar {
      --border: 0;
      --background: var(--app-color-surface);

      min-height: var(--app-tabbar-height);
      padding: 0;
      padding-bottom: env(safe-area-inset-bottom);
    }
    ion-tab-button {
      --color: var(--app-color-text-muted);
      --color-selected: var(--app-color-accent);
      --padding-top: var(--app-space-2);
      --padding-bottom: var(--app-space-2);
      --padding-start: var(--app-space-1);
      --padding-end: var(--app-space-1);

      flex: 1 1 0;
      min-width: 0;
      min-height: 44px;
      border-top: 2px solid transparent;
      font-size: var(--app-font-caption);
      font-weight: 500;
      gap: 2px;
    }
    /* Ionic sets 14 px on the label itself; caption size keeps "Financeiro" whole at 360 px. */
    ion-tab-button ion-label {
      max-width: 100%;
      font-size: var(--app-font-caption);
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    ion-tab-button.tab-selected {
      border-top-color: var(--app-color-accent);
      font-weight: 600;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-split-pane contentId="main" when="lg">
        <ion-menu contentId="main" menuId="nav" [disabled]="!viewport.desktop()">
          <ion-content>
            <div class="brand">{{ t('app.name') }}</div>
            <nav [attr.aria-label]="t('shell.navigation')">
              <ion-list lines="none">
                @for (dest of layout().all; track dest.id) {
                  <ion-item
                    button
                    [routerLink]="['/app', dest.path]"
                    routerLinkActive="active-link"
                    [detail]="false"
                  >
                    <app-icon slot="start" [name]="dest.icon" />
                    <ion-label>{{ t(dest.label) }}</ion-label>
                  </ion-item>
                }
              </ion-list>
            </nav>
          </ion-content>
        </ion-menu>

        <div class="ion-page" id="main">
          @if (viewport.desktop()) {
            <ion-header class="topbar ion-no-border" [class.scrolled]="scrolled()">
              <ion-toolbar>
                <ion-title>
                  <span
                    class="org"
                    [attr.title]="organizationName()"
                    [attr.aria-label]="organizationName()"
                    >{{ organizationName() ?? t('app.name') }}</span
                  >
                </ion-title>
                <ion-buttons slot="end">
                  <ng-container *ngTemplateOutlet="contextActions" />
                </ion-buttons>
              </ion-toolbar>
            </ion-header>
          } @else {
            <div class="context-row">
              <span
                class="org"
                [attr.title]="organizationName()"
                [attr.aria-label]="organizationName()"
                >{{ organizationName() ?? t('app.name') }}</span
              >
              <div class="context-actions">
                <ng-container *ngTemplateOutlet="contextActions" />
              </div>
            </div>
          }

          @if (registryBlock.blocked()) {
            <app-alert-banner
              class="registry-block"
              tone="warning"
              [title]="t('registryBlocked.title')"
              [body]="t('registryBlocked.body')"
              [dismissible]="true"
              [dismissLabel]="t('registryBlocked.dismiss')"
              (dismissed)="registryBlock.dismiss()"
            />
          }

          <ion-router-outlet class="outlet" />

          @if (!viewport.desktop() && layout().all.length > 0) {
            <ion-footer>
              <ion-tab-bar [selectedTab]="selectedTab()" [attr.aria-label]="t('shell.navigation')">
                @for (dest of layout().tabs; track dest.id) {
                  <ion-tab-button [tab]="dest.id" (click)="go(dest.path)">
                    <app-icon [name]="dest.icon" [size]="24" />
                    <ion-label>{{ t(dest.label) }}</ion-label>
                  </ion-tab-button>
                }
                @if (layout().more.length > 0) {
                  <ion-tab-button tab="mais" (click)="go('mais')">
                    <app-icon name="ellipsis" [size]="24" />
                    <ion-label>{{ t('nav.mais') }}</ion-label>
                  </ion-tab-button>
                }
              </ion-tab-bar>
            </ion-footer>
          }
        </div>
      </ion-split-pane>

      <ng-template #contextActions>
        @if (session.activeUnit(); as unit) {
          <ion-button
            class="unit-button"
            fill="clear"
            [attr.aria-label]="t('shell.unitButton', { unit: unit.name })"
            [disabled]="switchableUnits().length < 2"
            (click)="openUnits($event)"
          >
            <span>{{ unit.name }}</span>
            @if (switchableUnits().length > 1) {
              <app-icon slot="end" name="chevron-down" />
            }
          </ion-button>
        }
        <app-notification-bell />
        <ion-button
          class="account-button"
          fill="clear"
          [attr.aria-label]="t('shell.account')"
          (click)="openAccount($event)"
        >
          <app-icon slot="icon-only" name="circle-user" [size]="24" />
        </ion-button>
      </ng-template>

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
        #unitsPopover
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
        #accountPopover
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
              <ion-label class="destructive">{{ t('shell.signOutAll') }}</ion-label>
            </ion-item>
          </ion-list>
        </ng-template>
      </ion-popover>
    </ng-container>
  `,
})
export class ShellComponent {
  readonly session = inject(SessionStore);
  protected readonly registryBlock = inject(RegistryBlockService);
  readonly viewport = inject(Viewport);
  private readonly router = inject(Router);
  private readonly nav = inject(NavController);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly transloco = inject(TranslocoService);
  /** Starts the realtime connection for the signed-in session (lives as long as the shell). */
  private readonly realtime = inject(RealtimeService);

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
  /** Flat top bar (lg+) gets its 1 px line only once the page content has scrolled. */
  readonly scrolled = signal(false);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly unitsPopover = viewChild<IonPopover>('unitsPopover');
  private readonly accountPopover = viewChild<IonPopover>('accountPopover');
  /** Last in-shell navigation (unit switch); sign-out waits for it before swapping the root page. */
  private pendingNavigation: Promise<unknown> = Promise.resolve();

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
    const sub = this.router.events
      .pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe(() => {
        this.scrolled.set(false);
        setTimeout(() => this.watchScroll());
      });
    inject(DestroyRef).onDestroy(() => sub.unsubscribe());
    setTimeout(() => this.watchScroll());
  }

  private watchScroll(): void {
    const contents = this.host.nativeElement.querySelectorAll<HTMLIonContentElement>(
      'ion-router-outlet > .ion-page:not(.ion-page-hidden) ion-content',
    );
    contents.forEach((content) => {
      if (content.dataset['scrollWatched']) return;
      content.dataset['scrollWatched'] = 'true';
      content.scrollEvents = true;
      content.addEventListener('ionScroll', (event) =>
        this.scrolled.set((event as CustomEvent<{ scrollTop: number }>).detail.scrollTop > 0),
      );
    });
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

  switchUnit(unitId: string): Promise<void> {
    const task = this.runSwitchUnit(unitId);
    this.pendingNavigation = task.catch(() => undefined);
    return task;
  }

  private async runSwitchUnit(unitId: string): Promise<void> {
    await this.closeOverlay(this.unitsPopover(), this.unitsOpen);
    if (unitId === this.session.activeUnit()?.id) return;
    if (await this.session.switchUnit(unitId)) {
      await this.router.navigate(['/app']);
    }
  }

  /**
   * Waits for a popover to finish dismissing. Swapping pages while an overlay or an
   * in-shell navigation is still animating can leave the next root page hidden.
   */
  private async closeOverlay(
    popover: IonPopover | undefined,
    open: { set(value: boolean): void },
  ): Promise<void> {
    const dismissed = popover?.dismiss().catch(() => false);
    open.set(false);
    await dismissed;
  }

  async changeOrganization(): Promise<void> {
    this.accountOpen.set(false);
    await this.router.navigate(['/organizacao']);
  }

  async signOut(): Promise<void> {
    await this.closeOverlay(this.accountPopover(), this.accountOpen);
    await this.pendingNavigation;
    await this.session.logout();
    await this.nav.navigateRoot('/entrar', { animated: false });
  }

  async signOutEverywhere(): Promise<void> {
    await this.closeOverlay(this.accountPopover(), this.accountOpen);
    await this.pendingNavigation;
    const t = (key: string) => this.transloco.translate(key);
    const confirmed = await this.confirmDialog.confirm({
      title: t('shell.signOutAllTitle'),
      consequence: t('shell.signOutAllMessage'),
      confirmLabel: t('shell.signOutAllConfirm'),
      cancelLabel: t('common.cancel'),
    });
    if (!confirmed) return;
    await this.session.logoutAll();
    await this.nav.navigateRoot('/entrar', { animated: false });
  }
}
