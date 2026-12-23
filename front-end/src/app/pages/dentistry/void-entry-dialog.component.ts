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
import { formatDateTime } from '../medical-records/medical-records-rules';
import {
  VOID_REASON_MAX,
  VOID_REASON_MIN,
  faceCode,
  isValidVoidReason,
  type MarkView,
} from './dentistry-rules';

export type VoidError = 'reason' | 'network' | null;

/**
 * Destructive confirmation to void an entry, with a required reason (5–300 after trim).
 * Cancel takes the initial focus. The reason survives a failed attempt so the user can retry.
 */
@Component({
  selector: 'app-void-entry-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective],
  styleUrls: [
    '../../ui/confirm-dialog/confirm-dialog.component.scss',
    './void-entry-dialog.component.scss',
  ],
  template: `
    <section
      *transloco="let t"
      class="dialog"
      aria-labelledby="void-title"
      aria-describedby="void-text"
    >
      <h2 id="void-title" class="dialog__title">{{ t('dentistry.void.title') }}</h2>
      <p id="void-text" class="dialog__text">
        {{
          t('dentistry.void.consequence', {
            name: mark().name,
            tooth: mark().tooth,
            faces: faces(),
            date: when(),
          })
        }}
        @if (mark().planItemId) {
          <span class="plan">{{ t('dentistry.void.planBack') }}</span>
        }
      </p>
      <label class="field">
        <span>{{ t('dentistry.void.reason') }}</span>
        <textarea
          rows="3"
          [attr.maxlength]="max"
          [value]="reason()"
          [attr.aria-invalid]="error() === 'reason'"
          [attr.aria-describedby]="error() === 'reason' ? 'void-reason-error' : 'void-reason-count'"
          (input)="reason.set($any($event.target).value)"
        ></textarea>
        <span id="void-reason-count" class="count">{{ length() }}/{{ max }}</span>
      </label>
      @if (error() === 'reason') {
        <p id="void-reason-error" class="error" role="alert">
          {{ t('dentistry.void.reasonInvalid', { min: min, max: max }) }}
        </p>
      } @else if (error() === 'network') {
        <p class="error" role="alert">{{ t('dentistry.void.failed') }}</p>
      }
      <div class="dialog__actions">
        <button #cancel type="button" class="btn btn--cancel" (click)="cancelled.emit()">
          {{ t('dentistry.void.cancel') }}
        </button>
        <button
          type="button"
          class="btn btn--confirm"
          [disabled]="!valid() || busy()"
          (click)="confirm()"
        >
          {{ error() === 'network' ? t('dentistry.void.retry') : t('dentistry.void.confirm') }}
        </button>
      </div>
    </section>
  `,
})
export class VoidEntryDialog {
  readonly mark = input.required<MarkView>();
  readonly zone = input<string | undefined>();
  readonly busy = input(false);
  readonly error = input<VoidError>(null);
  readonly confirmed = output<string>();
  readonly cancelled = output<void>();

  protected readonly min = VOID_REASON_MIN;
  protected readonly max = VOID_REASON_MAX;
  protected readonly reason = signal('');
  protected readonly length = computed(() => this.reason().trim().length);
  protected readonly valid = computed(() => isValidVoidReason(this.reason()));
  protected readonly faces = computed(
    () =>
      this.mark()
        .faces.map((f) => faceCode(f, this.mark().tooth))
        .join('-') || '—',
  );
  protected readonly when = computed(() => {
    const at = this.mark().recordedAt;
    return at ? formatDateTime(at, this.zone()) : '';
  });

  private readonly cancel = viewChild<ElementRef<HTMLButtonElement>>('cancel');

  constructor() {
    afterNextRender(() => this.cancel()?.nativeElement.focus());
  }

  protected confirm(): void {
    if (!this.valid() || this.busy()) return;
    this.confirmed.emit(this.reason().trim());
  }
}
