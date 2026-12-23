import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppFieldError } from '../../ui/field-error/field-error.component';

/** Asks for the evolution text that goes with the batch. Failure keeps the text and the sheet. */
@Component({
  selector: 'app-evolution-sheet',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonButton, AppAlertBanner, AppFieldError],
  styleUrls: ['../agenda/agenda-form.styles.scss', './tooth-sheet.component.scss'],
  template: `
    <form class="sheet" novalidate *transloco="let t" (submit)="$event.preventDefault(); send()">
      <h2>
        {{
          t(count() === 1 ? 'dentistry.save.titleOne' : 'dentistry.save.titleMany', {
            count: count(),
          })
        }}
      </h2>
      @if (failed()) {
        <app-alert-banner tone="critical" [title]="t('dentistry.save.failed')" role="alert" />
      }
      <label class="field">
        <span>{{ t('dentistry.save.text') }}</span>
        <textarea
          rows="5"
          [value]="text()"
          [attr.aria-invalid]="showError() ? 'true' : null"
          (input)="text.set($any($event.target).value)"
        ></textarea>
        @if (showError()) {
          <app-field-error [message]="t('dentistry.save.textRequired')" />
        }
      </label>
      <p class="muted">{{ t('dentistry.save.hint') }}</p>
      <div class="actions">
        <ion-button type="button" fill="outline" [disabled]="busy()" (click)="dismissed.emit()">
          {{ t('dentistry.save.cancel') }}
        </ion-button>
        <ion-button type="submit" [disabled]="busy()">
          {{
            t(
              busy()
                ? 'dentistry.save.saving'
                : failed()
                  ? 'dentistry.save.retry'
                  : 'dentistry.save.confirm'
            )
          }}
        </ion-button>
      </div>
    </form>
  `,
})
export class EvolutionSheet {
  readonly count = input.required<number>();
  readonly busy = input(false);
  readonly failed = input(false);
  readonly submitted = output<string>();
  readonly dismissed = output<void>();

  protected readonly text = signal('');
  private readonly attempted = signal(false);
  protected readonly showError = computed(() => this.attempted() && !this.text().trim());

  protected send(): void {
    this.attempted.set(true);
    const text = this.text().trim();
    if (text && !this.busy()) this.submitted.emit(text);
  }
}
