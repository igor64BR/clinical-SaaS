import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  input,
  isDevMode,
  output,
} from '@angular/core';
import { AppIcon } from '../icon/icon.component';
import { StatusTone, TONE_ICON } from '../status-tone';

/** Inline or top-of-page alert. Critical alerts cannot be dismissed. */
@Component({
  selector: 'app-alert-banner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppIcon],
  styleUrl: './alert-banner.component.scss',
  template: `
    <div
      [class]="'banner banner--' + tone()"
      [attr.role]="tone() === 'critical' ? 'alert' : 'status'"
    >
      <app-icon [name]="icon()" />
      <div class="banner__text">
        <p class="banner__title">{{ title() }}</p>
        @if (body()) {
          <p class="banner__body">{{ body() }}</p>
        }
        <ng-content />
      </div>
      @if (canDismiss()) {
        <button
          type="button"
          class="banner__close"
          [attr.aria-label]="dismissLabel()"
          (click)="dismissed.emit()"
        >
          <app-icon name="x" />
        </button>
      }
    </div>
  `,
})
export class AppAlertBanner implements OnInit {
  readonly tone = input.required<StatusTone>();
  readonly title = input.required<string>();
  readonly body = input('');
  readonly dismissible = input(false);
  /** Accessible name of the close button (translated by the caller). */
  readonly dismissLabel = input('');
  readonly dismissed = output<void>();

  protected readonly icon = computed(() => TONE_ICON[this.tone()]);
  protected readonly canDismiss = computed(() => this.dismissible() && this.tone() !== 'critical');

  ngOnInit(): void {
    if (isDevMode() && this.dismissible() && this.tone() === 'critical') {
      throw new Error('app-alert-banner: a critical alert must not be dismissible.');
    }
  }
}
