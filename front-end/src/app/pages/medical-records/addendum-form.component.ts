import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppFieldError } from '../../ui/field-error/field-error.component';
import { hasErrors, validateAddendum, type AddendumErrors } from './medical-records-rules';

export interface AddendumDraft {
  reason: string;
  text: string;
}

/** Reason and text, both required. The original evolution is never touched (D-11/D-12). */
@Component({
  selector: 'app-addendum-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonButton, AppAlertBanner, AppFieldError],
  styleUrls: ['../agenda/agenda-form.styles.scss', './record.styles.scss'],
  template: `
    <form class="form" novalidate *transloco="let t" (submit)="$event.preventDefault(); submit()">
      <p class="meta">{{ t('medicalRecords.addendum.hint') }}</p>
      @if (failed()) {
        <app-alert-banner tone="critical" [title]="t('medicalRecords.addendum.failed')" />
      }
      <label class="field">
        <span>{{ t('medicalRecords.addendum.reason') }}</span>
        <input
          type="text"
          maxlength="200"
          [value]="reason()"
          [attr.aria-invalid]="errors().reason ? 'true' : null"
          (input)="reason.set($any($event.target).value)"
        />
        @if (errors().reason; as key) {
          <app-field-error [message]="t(key)" />
        }
      </label>
      <label class="field">
        <span>{{ t('medicalRecords.addendum.text') }}</span>
        <textarea
          rows="4"
          [value]="text()"
          [attr.aria-invalid]="errors().text ? 'true' : null"
          (input)="text.set($any($event.target).value)"
        ></textarea>
        @if (errors().text; as key) {
          <app-field-error [message]="t(key)" />
        }
      </label>
      <div class="actions">
        <ion-button type="submit" [disabled]="busy()">
          {{ t(busy() ? 'medicalRecords.addendum.saving' : 'medicalRecords.addendum.submit') }}
        </ion-button>
        <ion-button fill="outline" (click)="cancelled.emit()">{{ t('common.cancel') }}</ion-button>
      </div>
    </form>
  `,
})
export class AddendumForm {
  readonly busy = input(false);
  readonly failed = input(false);
  readonly submitted = output<AddendumDraft>();
  readonly cancelled = output<void>();

  protected readonly reason = signal('');
  protected readonly text = signal('');
  protected readonly errors = signal<AddendumErrors>({});

  protected submit(): void {
    const errors = validateAddendum(this.reason(), this.text());
    this.errors.set(errors);
    if (hasErrors(errors)) return;
    this.submitted.emit({ reason: this.reason().trim(), text: this.text().trim() });
  }
}
