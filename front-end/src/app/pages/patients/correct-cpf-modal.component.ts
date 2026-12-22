import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonModal } from '@ionic/angular/ion-modal';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppMask } from '../../ui/mask/mask.directive';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { isValidCpf } from './patient-rules';

/** Asks the new CPF once. The caller confirms and saves (RF-PAC-04). */
@Component({
  selector: 'app-correct-cpf-modal',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoDirective,
    IonModal,
    IonContent,
    IonButton,
    AppTextField,
    AppMask,
  ],
  styles: `
    .page {
      display: grid;
      gap: var(--app-space-4);
      padding: var(--app-space-4);
    }
    h1 {
      margin: 0;
    }
    p {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }
  `,
  template: `
    <ion-modal [isOpen]="open()" (didDismiss)="closed.emit()">
      <ng-template>
        <ion-content *transloco="let t">
          <form class="page" (submit)="submit($event)" novalidate>
            <h1 class="app-page__title">{{ t('patients.correctCpf.title') }}</h1>
            <p>{{ t('patients.correctCpf.help') }}</p>
            <app-text-field
              [label]="t('patients.correctCpf.field')"
              [required]="true"
              [requiredLabel]="t('patients.required')"
              [error]="showError() ? t('patients.errors.cpf') : ''"
            >
              <input [formControl]="cpf" appMask="cpf" />
            </app-text-field>
            <div class="actions">
              <ion-button type="submit">{{ t('patients.correctCpf.continue') }}</ion-button>
              <ion-button type="button" fill="outline" (click)="closed.emit()">
                {{ t('common.cancel') }}
              </ion-button>
            </div>
          </form>
        </ion-content>
      </ng-template>
    </ion-modal>
  `,
})
export class CorrectCpfModal {
  readonly open = input(false);
  readonly submitted = output<string>();
  readonly closed = output<void>();

  protected readonly cpf = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });
  protected readonly showError = signal(false);

  protected submit(event: Event): void {
    event.preventDefault();
    const value = this.cpf.value;
    if (!isValidCpf(value)) {
      this.showError.set(true);
      return;
    }
    this.showError.set(false);
    this.cpf.reset('');
    this.submitted.emit(value.replace(/\D/g, ''));
  }
}
