import { safeReturnUrl } from '../../core/navigation/safe-return-url';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { NavController } from '@ionic/angular/nav-controller';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { SessionStore } from '../../core/session/session.store';

/** W-IAM-12: pick the organization before entering the shell. */
@Component({
  selector: 'app-organization-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonList,
    IonItem,
    IonLabel,
    IonButton,
    AppIcon,
    AppAlertBanner,
  ],
  styles: `
    .page {
      padding-top: var(--app-space-7);
    }
    ion-list {
      display: grid;
      gap: var(--app-space-3);
      background: transparent;
    }
    ion-item {
      --background: var(--app-color-surface-raised);
      --border-radius: var(--app-radius-lg);
      border-radius: var(--app-radius-lg);
      box-shadow: var(--app-shadow-floating);
    }
    app-alert-banner {
      display: block;
      margin-bottom: var(--app-space-4);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page app-page--narrow page">
          <h1 class="app-page__title">{{ t('organization.title') }}</h1>
          @if (failed()) {
            <app-alert-banner tone="critical" [title]="t('organization.failed')" />
          }
          <ion-list lines="none">
            @for (org of session.organizations(); track org.id) {
              <ion-item button [detail]="false" [disabled]="busy()" (click)="choose(org.id)">
                <ion-label>{{ org.name }}</ion-label>
                <app-icon slot="end" name="chevron-right" />
              </ion-item>
            }
          </ion-list>
          <ion-button fill="clear" (click)="signOut()">{{ t('shell.signOut') }}</ion-button>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class OrganizationPickerPage {
  readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly nav = inject(NavController);
  readonly busy = signal(false);
  readonly failed = signal(false);

  async choose(organizationId: string): Promise<void> {
    this.busy.set(true);
    this.failed.set(false);
    const ok = await this.session.selectOrganization(organizationId);
    this.busy.set(false);
    if (ok) {
      await this.router.navigateByUrl(
        safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl')),
      );
    } else {
      this.failed.set(true);
    }
  }

  async signOut(): Promise<void> {
    await this.session.logout();
    await this.nav.navigateRoot('/entrar', { animated: false });
  }
}
