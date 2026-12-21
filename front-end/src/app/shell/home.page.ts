import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionStore } from '../core/session/session.store';

/** Neutral landing for profiles with no built destination yet: where you are, one sentence. */
@Component({
  selector: 'app-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonContent],
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-2);
    }
    .page .app-page__title {
      margin: 0;
    }
    .where {
      margin: 0;
      color: var(--app-color-text);
      font-weight: 500;
    }
    .lead {
      max-width: 48ch;
      margin: 0;
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <h1 class="app-page__title">{{ t('home.title') }}</h1>
          @if (session.context()?.organization?.name; as org) {
            <p class="where">
              {{ org }}
              @if (session.activeUnit(); as unit) {
                · {{ unit.name }}
              }
            </p>
          }
          <p class="lead">{{ t('home.message') }}</p>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class HomePage {
  readonly session = inject(SessionStore);
}
