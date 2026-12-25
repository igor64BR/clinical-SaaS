import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { PatientsService } from '../patients/patients.service';

type State = 'idle' | 'busy' | 'failed' | 'invalid';

/**
 * `/confirm-account-link?token=`: the signed-in account accepts the link the clinic sent by
 * e-mail. Explicit button (never on load): link scanners must not confirm on the holder's behalf.
 */
@Component({
  selector: 'app-confirm-account-link',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonContent, IonButton, AppAlertBanner],
  styles: `
    .page {
      padding-top: var(--app-space-7);
    }
    p {
      margin: 0 0 var(--app-space-4);
      color: var(--app-color-text-muted);
    }
    app-alert-banner {
      display: block;
      margin-bottom: var(--app-space-4);
    }
    ion-button {
      margin: 0 0 var(--app-space-2);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page app-page--narrow page">
          <h1 class="app-page__title">{{ t('accountLink.title') }}</h1>
          @if (!token() || state() === 'invalid') {
            <app-alert-banner tone="critical" [title]="t('accountLink.invalid')" />
          } @else {
            @if (state() === 'failed') {
              <app-alert-banner tone="critical" [title]="t('accountLink.failed')" />
            }
            <p>{{ t('accountLink.explain') }}</p>
            <ion-button expand="block" [disabled]="state() === 'busy'" (click)="confirm()">
              {{ t('accountLink.confirm') }}
            </ion-button>
          }
          <ion-button expand="block" fill="clear" (click)="leave()">
            {{ t('accountLink.notNow') }}
          </ion-button>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class ConfirmAccountLinkPage {
  /** Query param from the e-mail link. */
  readonly token = input<string>();

  readonly session = inject(SessionStore);
  private readonly patients = inject(PatientsService);
  private readonly router = inject(Router);

  readonly state = signal<State>('idle');

  async confirm(): Promise<void> {
    const token = this.token();
    if (!token) return;
    this.state.set('busy');
    const result = await this.patients.confirmAccountLink(token);
    if (!result.ok) {
      this.state.set(result.status === 404 ? 'invalid' : 'failed');
      return;
    }
    // The new organization only enters the session with a fresh token for it.
    const switched = await this.session.selectOrganization(result.data.organizationId);
    await this.router.navigate(switched ? ['/app'] : ['/organizacao']);
  }

  leave(): void {
    void this.router.navigate(['/app']);
  }
}
