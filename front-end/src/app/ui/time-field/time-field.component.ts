import { ChangeDetectionStrategy, Component, inject, input, model } from '@angular/core';
import { Viewport } from '../../core/navigation/viewport';
import { AppTimeInput } from '../time-input/time-input.component';
import { AppTimeWheel } from '../time-wheel/time-wheel.component';

/**
 * Free-time choice that follows the D-64 breakpoint: roller on phones and tablets (touch),
 * typed `HH:mm` with a free-time list on desktop. Both only accept times from `times`.
 */
@Component({
  selector: 'app-time-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppTimeInput, AppTimeWheel],
  styles: `
    :host {
      display: block;
    }
  `,
  template: `
    @if (desktop()) {
      <app-time-input
        [times]="times()"
        [(value)]="value"
        [ariaLabel]="ariaLabel()"
        [listLabel]="listLabel()"
        [invalidLabel]="invalidLabel()"
      />
    } @else {
      <app-time-wheel
        [times]="times()"
        [(value)]="value"
        [hourLabel]="hourLabel()"
        [minuteLabel]="minuteLabel()"
        [ariaLabel]="ariaLabel()"
      />
    }
  `,
})
export class AppTimeField {
  readonly times = input.required<string[]>();
  readonly value = model<string | null>(null);
  readonly ariaLabel = input.required<string>();
  readonly hourLabel = input.required<string>();
  readonly minuteLabel = input.required<string>();
  readonly listLabel = input.required<string>();
  readonly invalidLabel = input.required<string>();

  protected readonly desktop = inject(Viewport).desktop;
}
