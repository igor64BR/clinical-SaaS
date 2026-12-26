import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { IonFooter } from '@ionic/angular/ion-footer';

/**
 * Final actions of a page. Below lg: pinned to the bottom, full width, equal buttons (>= 44 px).
 * From lg: right-aligned, buttons sized to their text; primary goes last.
 */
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
    @media (min-width: 992px) {
      .bar {
        justify-content: flex-end;
        max-width: var(--action-bar-content-width, none);
        padding-inline: var(--app-space-5);
      }
      .bar ::ng-deep ion-button {
        flex: 0 0 auto;
        min-width: 160px;
        min-height: 40px;
      }
    }
  `,
  template: `
    <ion-footer class="ion-no-border">
      <div
        class="bar"
        role="group"
        [style.--action-bar-content-width]="contentWidth() || null"
        [attr.aria-label]="ariaLabel() || null"
      >
        <ng-content />
      </div>
    </ion-footer>
  `,
})
export class AppActionBar {
  readonly ariaLabel = input('');
  /** From lg up, buttons line up with the right edge of a page this wide (default: viewport). */
  readonly contentWidth = input('');
}
