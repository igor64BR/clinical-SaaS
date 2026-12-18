import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { AppIcon } from '../icon/icon.component';

/** Error or help line below a field: icon + text, never color alone. */
@Component({
  selector: 'app-field-error',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppIcon],
  styleUrl: './field-error.component.scss',
  template: `
    <p class="field-error" role="alert">
      <app-icon name="circle-alert" />
      <span>{{ message() }}</span>
    </p>
  `,
})
export class AppFieldError {
  readonly message = input.required<string>();
}
