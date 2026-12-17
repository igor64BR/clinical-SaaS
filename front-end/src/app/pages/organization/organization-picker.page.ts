import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionStore } from '../../core/session/session.store';

/** W-IAM-12: pick the organization before entering the shell. */
@Component({
  selector: 'app-organization-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonContent, IonList, IonItem, IonLabel, IonButton],
  styles: `
    .page {
      max-width: 480px;
      margin: 0 auto;
      padding: 48px 16px 24px;
    }
    h1 {
      margin: 0 0 16px;
      font-size: 1.5rem;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="page">
          <h1>{{ t('organization.title') }}</h1>
          @if (failed()) {
            <p role="alert">{{ t('organization.failed') }}</p>
          }
          <ion-list lines="full">
            @for (org of session.organizations(); track org.id) {
              <ion-item button detail [disabled]="busy()" (click)="choose(org.id)">
                <ion-label>{{ org.name }}</ion-label>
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
  readonly busy = signal(false);
  readonly failed = signal(false);

  async choose(organizationId: string): Promise<void> {
    this.busy.set(true);
    this.failed.set(false);
    const ok = await this.session.selectOrganization(organizationId);
    this.busy.set(false);
    if (ok) {
      await this.router.navigate(['/app']);
    } else {
      this.failed.set(true);
    }
  }

  async signOut(): Promise<void> {
    await this.session.logout();
    await this.router.navigate(['/entrar']);
  }
}
