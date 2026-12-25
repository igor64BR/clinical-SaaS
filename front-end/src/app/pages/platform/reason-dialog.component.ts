import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterNextRender,
  computed,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { REASON_MAX, REASON_MIN, isValidReason } from './platform-rules';

export type ReasonDialogError = 'invalid' | 'stale' | 'failed' | null;

/**
 * Destructive confirmation with a required reason (10 to 500 chars after trim).
 * Cancel takes the first focus; the confirm button stays off until the reason is valid.
 * The text survives a failed attempt so the user can retry.
 */
@Component({
  selector: 'app-reason-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, AppTextField],
  styleUrls: ['../../ui/confirm-dialog/confirm-dialog.component.scss'],
  styles: `
    app-text-field {
      display: block;
      margin-bottom: var(--app-space-4);
    }
    textarea {
      padding-block: var(--app-space-3);
      resize: vertical;
    }
    .count {
      margin: calc(var(--app-space-3) * -1) 0 var(--app-space-4);
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
      text-align: end;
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
    <section
      *transloco="let t"
      class="dialog"
      aria-labelledby="reason-title"
      aria-describedby="reason-text"
    >
      <h2 id="reason-title" class="dialog__title">{{ title() }}</h2>
      <p id="reason-text" class="dialog__text">{{ consequence() }}</p>
      <app-text-field
        [label]="label()"
        [required]="true"
        [requiredLabel]="t('platform.required')"
        [hint]="hint()"
        [error]="
          touchedShort() ? t('platform.reason.tooShort', { missing: missing(), min: min }) : ''
        "
      >
        <textarea
          rows="3"
          [attr.maxlength]="max"
          [value]="reason()"
          (input)="reason.set($any($event.target).value); touched.set(true)"
          (blur)="touched.set(true)"
        ></textarea>
      </app-text-field>
      <p class="count" aria-hidden="true">
        {{ t('platform.reason.count', { count: length(), max }) }}
      </p>
      @if (error() === 'stale') {
        <p class="error" role="alert">{{ t('platform.organization.staleStatus') }}</p>
      } @else if (error()) {
        <p class="error" role="alert">{{ t('platform.organization.actionFailed') }}</p>
      }
      <div class="dialog__actions">
        <button #cancel type="button" class="btn btn--cancel" (click)="cancelled.emit()">
          {{ t('platform.reason.cancel') }}
        </button>
        <button
          type="button"
          class="btn"
          [class.btn--confirm]="destructive()"
          [class.btn--primary]="!destructive()"
          [disabled]="!valid() || busy()"
          (click)="confirm()"
        >
          {{ error() === 'failed' ? t('platform.reason.retry') : confirmLabel() }}
        </button>
      </div>
    </section>
  `,
})
export class ReasonDialog {
  readonly title = input.required<string>();
  readonly consequence = input.required<string>();
  readonly label = input.required<string>();
  readonly hint = input('');
  readonly confirmLabel = input.required<string>();
  readonly destructive = input(true);
  readonly busy = input(false);
  readonly error = input<ReasonDialogError>(null);
  readonly confirmed = output<string>();
  readonly cancelled = output<void>();

  protected readonly min = REASON_MIN;
  protected readonly max = REASON_MAX;
  protected readonly reason = signal('');
  protected readonly touched = signal(false);
  protected readonly length = computed(() => this.reason().trim().length);
  protected readonly valid = computed(() => isValidReason(this.reason()));
  protected readonly missing = computed(() => Math.max(0, REASON_MIN - this.length()));
  protected readonly touchedShort = computed(() => this.touched() && this.length() < REASON_MIN);

  private readonly cancel = viewChild<ElementRef<HTMLButtonElement>>('cancel');

  constructor() {
    afterNextRender(() => this.cancel()?.nativeElement.focus());
  }

  protected confirm(): void {
    if (!this.valid() || this.busy()) return;
    this.confirmed.emit(this.reason().trim());
  }
}
