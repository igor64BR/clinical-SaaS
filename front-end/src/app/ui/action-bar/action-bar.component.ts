import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { IonFooter } from '@ionic/angular/ion-footer';

/** Primary actions pinned to the bottom of a page, above the tab bar. Safe-area aware, buttons >= 44 px. */
@Component({
  selector: 'app-action-bar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IonFooter],
  styles: `
    :host {
      display: block;
    }
    ion-footer {
      border-top: 1px solid var(--app-color-border);
      background: var(--app-color-surface);
    }
    .bar {
      display: flex;
      gap: var(--app-space-2);
      max-width: 560px;
      margin: 0 auto;
      padding: var(--app-space-3) var(--app-space-4);
    }
    .bar ::ng-deep ion-button {
      flex: 1 1 0;
      min-width: 0;
      min-height: 44px;
      margin: 0;
    }
  `,
  template: `
    <ion-footer class="ion-no-border">
      <div class="bar" role="group" [attr.aria-label]="ariaLabel() || null"><ng-content /></div>
    </ion-footer>
  `,
})
export class AppActionBar {
  readonly ariaLabel = input('');
}
