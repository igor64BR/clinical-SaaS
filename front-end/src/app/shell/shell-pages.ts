import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { IonContent } from '@ionic/angular/ion-content';
import { IonButton } from '@ionic/angular/ion-button';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { TranslocoDirective } from '@jsverse/transloco';
import { findDestination, layoutFor } from '../core/navigation/nav-destinations';
import { SessionStore } from '../core/session/session.store';
import { AppIcon } from '../ui/icon/icon.component';

const pageStyles = `
  .page {
    display: flex;
    flex-direction: column;
    align-items: flex-start;
    gap: var(--app-space-3);
  }
  .page app-icon {
    color: var(--app-color-text-muted);
  }
  .page p {
    max-width: 48ch;
    margin: 0;
    color: var(--app-color-text-muted);
  }
  .page .app-page__title {
    margin: 0;
  }
`;

/** Destination whose module has not shipped yet: real route, real visibility rule, no data. */
@Component({
  selector: 'app-placeholder',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonContent, AppIcon],
  styles: pageStyles,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <app-icon name="construction" [size]="24" />
          <h1 class="app-page__title">{{ t(label()) }}</h1>
          <p>{{ t('placeholder.message') }}</p>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class PlaceholderPage {
  private readonly data = toSignal(inject(ActivatedRoute).data, {
    initialValue: {} as Record<string, unknown>,
  });
  readonly label = computed(
    () => findDestination(this.data()['destination'] as string)?.label ?? 'app.name',
  );
}

/** Typed route without permission. The server would answer 403 anyway (RNF-SEG-04). */
@Component({
  selector: 'app-forbidden',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, RouterLink, IonContent, IonButton, AppIcon],
  styles: pageStyles,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <app-icon name="lock" [size]="24" />
          <h1 class="app-page__title">{{ t('forbidden.title') }}</h1>
          <p>{{ t('forbidden.message') }}</p>
          <ion-button fill="solid" color="secondary" routerLink="/app">{{
            t('forbidden.back')
          }}</ion-button>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class ForbiddenPage {}

/** "Mais" tab on mobile: destinations that did not fit in the tab bar. */
@Component({
  selector: 'app-more',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, RouterLink, IonContent, IonList, IonItem, AppIcon, IonLabel],
  styles: `
    ion-item app-icon {
      margin-inline-end: var(--app-space-3);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <div class="app-page">
          <h1 class="app-page__title">{{ t('nav.mais') }}</h1>
          <ion-list>
            @for (dest of more(); track dest.id) {
              <ion-item [routerLink]="['/app', dest.path]" [detail]="false">
                <app-icon slot="start" [name]="dest.icon" />
                <ion-label>{{ t(dest.label) }}</ion-label>
              </ion-item>
            }
          </ion-list>
        </div>
      </ion-content>
    </ng-container>
  `,
})
export class MorePage {
  private readonly session = inject(SessionStore);
  readonly more = computed(() => layoutFor(this.session.context()).more);
}
