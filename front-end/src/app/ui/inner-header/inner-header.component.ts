import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AppIcon } from '../icon/icon.component';

/** Inner screens: minimal row with back button and title. */
@Component({
  selector: 'app-inner-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppIcon, RouterLink, TranslocoPipe],
  styles: `
    .inner-header {
      display: flex;
      align-items: center;
      gap: var(--app-space-2);
      margin: 0 0 var(--app-space-4) calc(var(--app-space-2) * -1);
    }
    .back {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 44px;
      height: 44px;
      border-radius: var(--app-radius-sm);
      color: var(--app-color-primary);
    }
    h1 {
      margin: 0;
      font-size: var(--app-font-title);
      font-weight: 600;
      line-height: var(--app-line-title);
    }
  `,
  template: `
    <header class="inner-header">
      <a class="back" [routerLink]="backLink()" [attr.aria-label]="'common.back' | transloco">
        <app-icon name="chevron-left" [size]="24" />
      </a>
      <h1>{{ title() }}</h1>
    </header>
  `,
})
export class AppInnerHeader {
  readonly title = input.required<string>();
  readonly backLink = input<string>('/app');
}
