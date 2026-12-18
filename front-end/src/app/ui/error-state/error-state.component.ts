import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoPipe } from '@jsverse/transloco';
import { AppIcon } from '../icon/icon.component';

/** Load/permission failure: announced as an alert, optional retry. Defaults come from the dictionary. */
@Component({
  selector: 'app-error-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppIcon, IonButton, TranslocoPipe],
  styleUrl: '../state.component.scss',
  template: `
    <div class="state" role="alert">
      <app-icon name="triangle-alert" [size]="24" />
      <h2 class="state__title">{{ title() || ('states.error.title' | transloco) }}</h2>
      <p class="state__text">{{ description() || ('states.error.description' | transloco) }}</p>
      @if (retryable()) {
        <ion-button fill="solid" color="secondary" (click)="retry.emit()">{{
          'common.retry' | transloco
        }}</ion-button>
      }
    </div>
  `,
})
export class AppErrorState {
  readonly title = input<string>('');
  readonly description = input<string>('');
  readonly retryable = input<boolean>(true);
  readonly retry = output<void>();
}
