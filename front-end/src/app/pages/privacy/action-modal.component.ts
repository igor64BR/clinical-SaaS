import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { IonModal } from '@ionic/angular/ion-modal';
import { TranslocoDirective } from '@jsverse/transloco';
import { Viewport } from '../../core/navigation/viewport';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { TEXT_MAX, isValidText, nameMatches } from './privacy-rules';

/**
 * Confirmation dialog of the privacy flows: bottom sheet at 360, centered modal on desktop.
 * Optional free text (`textLabel`, at least `textMin` characters) and optional typed-name
 * confirmation (`confirmName`, used by the irreversible erasure). Confirm stays off until valid.
 */
@Component({
  selector: 'app-privacy-action-modal',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IonModal, TranslocoDirective, AppTextField],
  styleUrls: ['../../ui/confirm-dialog/confirm-dialog.component.scss'],
  styles: `
    app-text-field {
      display: block;
      margin-bottom: var(--app-space-4);
    }
    .list {
      margin: 0 0 var(--app-space-4);
      padding-inline-start: var(--app-space-5);
      color: var(--app-color-text-muted);
    }
    .error {
      margin: 0 0 var(--app-space-4);
      color: var(--app-status-critical-fg);
      font-size: var(--app-font-caption);
    }
    .btn:disabled {
      cursor: not-allowed;
      opacity: 0.5;
    }
    .btn--primary {
      border-color: var(--app-color-primary);
      background: var(--app-color-primary);
      color: var(--app-color-on-primary);
    }
  `,
  template: `
    <ion-modal
      [class.confirm-modal]="desktop()"
      [isOpen]="open()"
      [breakpoints]="desktop() ? undefined : [0, 1]"
      [initialBreakpoint]="desktop() ? undefined : 1"
      (didDismiss)="dismissed()"
    >
      <ng-template>
        <section
          *transloco="let t"
          class="dialog"
          aria-labelledby="privacy-modal-title"
          aria-describedby="privacy-modal-text"
        >
          <h2 id="privacy-modal-title" class="dialog__title">{{ title() }}</h2>
          <p id="privacy-modal-text" class="dialog__text">{{ consequence() }}</p>
          @if (bullets().length) {
            <ul class="list">
              @for (line of bullets(); track line) {
                <li>{{ line }}</li>
              }
            </ul>
          }
          @if (textLabel()) {
            <app-text-field
              [label]="textLabel()"
              [required]="true"
              [requiredLabel]="t('privacy.required')"
              [hint]="t('privacy.minChars', { min: textMin() })"
            >
              <textarea
                rows="3"
                [attr.maxlength]="max"
                [value]="text()"
                (input)="text.set($any($event.target).value)"
              ></textarea>
            </app-text-field>
          }
          @if (confirmName()) {
            <app-text-field
              [label]="t('privacy.erase.nameLabel')"
              [hint]="t('privacy.erase.typeName', { name: confirmName() })"
              [required]="true"
              [requiredLabel]="t('privacy.required')"
            >
              <input
                type="text"
                autocomplete="off"
                [value]="typed()"
                (input)="typed.set($any($event.target).value)"
              />
            </app-text-field>
          }
          @if (failed()) {
            <p class="error" role="alert">{{ failed() }}</p>
          }
          <div class="dialog__actions">
            <button type="button" class="btn btn--cancel" (click)="cancelled.emit()">
              {{ t('common.cancel') }}
            </button>
            <button
              type="button"
              class="btn"
              data-testid="privacy-modal-confirm"
              [class.btn--confirm]="destructive()"
              [class.btn--primary]="!destructive()"
              [disabled]="!valid() || busy()"
              (click)="confirm()"
            >
              {{ confirmLabel() }}
            </button>
          </div>
        </section>
      </ng-template>
    </ion-modal>
  `,
})
export class PrivacyActionModal {
  readonly open = input(false);
  readonly title = input.required<string>();
  readonly consequence = input('');
  readonly bullets = input<string[]>([]);
  readonly confirmLabel = input.required<string>();
  readonly destructive = input(false);
  readonly textLabel = input('');
  readonly textMin = input(10);
  readonly confirmName = input('');
  readonly busy = input(false);
  readonly failed = input('');
  readonly confirmed = output<string>();
  readonly cancelled = output<void>();

  protected readonly max = TEXT_MAX;
  protected readonly desktop = inject(Viewport).desktop;
  protected readonly text = signal('');
  protected readonly typed = signal('');
  protected readonly valid = computed(
    () =>
      (!this.textLabel() || isValidText(this.text(), this.textMin())) &&
      (!this.confirmName() || nameMatches(this.typed(), this.confirmName())),
  );

  protected confirm(): void {
    if (!this.valid() || this.busy()) return;
    this.confirmed.emit(this.text().trim());
  }

  protected dismissed(): void {
    this.text.set('');
    this.typed.set('');
    this.cancelled.emit();
  }
}
