import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { AppIcon } from '../icon/icon.component';
import { IconName } from '../icon/icons';

/** Centered icon, title, text and optional action. Text comes from the caller (already translated). */
@Component({
  selector: 'app-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppIcon, IonButton],
  styleUrl: '../state.component.scss',
  template: `
    <div class="state">
      <app-icon [name]="icon()" [size]="24" />
      <h2 class="state__title">{{ title() }}</h2>
      @if (description()) {
        <p class="state__text">{{ description() }}</p>
      }
      @if (actionLabel()) {
        <ion-button (click)="action.emit()">{{ actionLabel() }}</ion-button>
      }
    </div>
  `,
})
export class AppEmptyState {
  readonly icon = input<IconName>('inbox');
  readonly title = input.required<string>();
  readonly description = input<string>('');
  readonly actionLabel = input<string>('');
  readonly action = output<void>();
}
