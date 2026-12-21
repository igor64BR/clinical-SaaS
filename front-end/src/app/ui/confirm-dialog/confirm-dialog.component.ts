import { ChangeDetectionStrategy, Component, inject, viewChild } from '@angular/core';
import { IonModal } from '@ionic/angular/ion-modal';
import { AppConfirmDialogContent } from './confirm-dialog-content.component';
import { ConfirmDialogService } from './confirm-dialog.service';

/** Mount once (app root). Renders the request of ConfirmDialogService in an ion-modal. */
@Component({
  selector: 'app-confirm-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IonModal, AppConfirmDialogContent],
  template: `
    <ion-modal
      class="confirm-modal"
      [isOpen]="!!service.request()"
      (didPresent)="content()?.focusCancel()"
      (didDismiss)="service.resolve(false)"
    >
      <ng-template>
        @if (service.request(); as options) {
          <app-confirm-dialog-content [options]="options" (decided)="service.resolve($event)" />
        }
      </ng-template>
    </ion-modal>
  `,
})
export class AppConfirmDialog {
  protected readonly service = inject(ConfirmDialogService);
  protected readonly content = viewChild(AppConfirmDialogContent);
}
