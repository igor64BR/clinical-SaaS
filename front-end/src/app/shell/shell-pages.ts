import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { IonContent } from '@ionic/angular/ion-content';
import { IonIcon } from '@ionic/angular/ion-icon';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { TranslocoDirective } from '@jsverse/transloco';
import { findDestination, layoutFor } from '../core/navigation/nav-destinations';
import { SessionStore } from '../core/session/session.store';

const pageStyles = `
  .page {
    max-width: 720px;
    margin: 0 auto;
    padding: 24px 16px;
    text-align: center;
  }
  .page ion-icon {
    font-size: 48px;
    color: var(--ion-color-medium);
  }
  h1 {
    font-size: 1.375rem;
  }
`;

/** Destination whose module has not shipped yet: real route, real visibility rule, no data. */
@Component({
  selector: 'app-placeholder',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonContent, IonIcon],
  styles: pageStyles,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="page">
          <ion-icon name="construct-outline" aria-hidden="true" />
          <h1>{{ t(label()) }}</h1>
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
  imports: [TranslocoDirective, RouterLink, IonContent, IonIcon],
  styles: pageStyles,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="page">
          <ion-icon name="lock-closed-outline" aria-hidden="true" />
          <h1>{{ t('forbidden.title') }}</h1>
          <p>{{ t('forbidden.message') }}</p>
          <a routerLink="/app">{{ t('forbidden.back') }}</a>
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
  imports: [TranslocoDirective, RouterLink, IonContent, IonList, IonItem, IonIcon, IonLabel],
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <h1 class="ion-padding-horizontal">{{ t('nav.mais') }}</h1>
        <ion-list>
          @for (dest of more(); track dest.id) {
            <ion-item [routerLink]="['/app', dest.path]">
              <ion-icon slot="start" [name]="dest.icon" aria-hidden="true" />
              <ion-label>{{ t(dest.label) }}</ion-label>
            </ion-item>
          }
        </ion-list>
      </ion-content>
    </ng-container>
  `,
})
export class MorePage {
  private readonly session = inject(SessionStore);
  readonly more = computed(() => layoutFor(this.session.context()).more);
}
