import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  ViewEncapsulation,
  afterRenderEffect,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { AppFieldError } from '../field-error/field-error.component';
import { AppIcon } from '../icon/icon.component';

let nextId = 0;

/**
 * Outlined text field with floating label. Project one native `input` or `textarea`
 * (formControlName, appMask and so on stay on it). Texts come translated.
 * The label rests inside the box and rises onto the top border on focus or with a value.
 */
@Component({
  selector: 'app-text-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.None,
  imports: [AppFieldError, AppIcon],
  styleUrl: './text-field.component.scss',
  host: {
    '(focusin)': 'focused.set(true)',
    '(focusout)': 'focused.set(false); sync()',
    '(input)': 'sync()',
    '(change)': 'sync()',
  },
  template: `
    <div
      class="tf"
      [class.tf--floating]="floating()"
      [class.tf--focused]="focused()"
      [class.tf--readonly]="readonly()"
      [class.tf--invalid]="!!error()"
      [class.tf--select]="isSelect()"
      [class.tf--revealable]="revealable()"
    >
      <div class="tf__box">
        <ng-content />
        @if (isSelect()) {
          <app-icon class="tf__chevron" name="chevron-down" />
        }
        @if (revealable()) {
          <button
            type="button"
            class="tf__reveal"
            [attr.aria-label]="revealed() ? concealLabel() : revealLabel()"
            [attr.aria-pressed]="revealed()"
            (click)="toggleReveal()"
          >
            <app-icon [name]="revealed() ? 'eye-off' : 'eye'" />
          </button>
        }
        <label class="tf__label" [attr.for]="controlId">
          {{ label() }}
          @if (required()) {
            <span class="tf__required" aria-hidden="true">*</span>
            @if (requiredLabel()) {
              <span class="sr-only">({{ requiredLabel() }})</span>
            }
          }
        </label>
      </div>
      @if (hint()) {
        <p class="tf__hint" [id]="hintId">{{ hint() }}</p>
      }
      @if (error()) {
        <app-field-error [id]="errorId" [message]="error()" />
      }
    </div>
  `,
})
export class AppTextField {
  readonly label = input.required<string>();
  readonly hint = input('');
  readonly error = input('');
  readonly required = input(false);
  /** Text read by screen readers for the required marker. */
  readonly requiredLabel = input('');
  readonly readonly = input(false);
  /** Adds a show/hide button for password inputs. */
  readonly revealable = input(false);
  readonly revealLabel = input('');
  readonly concealLabel = input('');

  protected readonly revealed = signal(false);
  protected readonly isSelect = signal(false);
  protected readonly focused = signal(false);
  private readonly filled = signal(false);
  protected readonly floating = computed(() => this.focused() || this.filled());

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly uid = nextId++;
  protected readonly controlId = `text-field-${this.uid}`;
  protected readonly hintId = `text-field-hint-${this.uid}`;
  protected readonly errorId = `text-field-error-${this.uid}`;

  constructor() {
    afterRenderEffect(() => {
      const control = this.control();
      if (!control) return;
      if (!control.id) control.id = this.controlId;
      // An empty-but-present placeholder lets CSS see "has value" for programmatic changes too.
      control.setAttribute('placeholder', ' ');
      const describedBy = [this.hint() && this.hintId, this.error() && this.errorId]
        .filter(Boolean)
        .join(' ');
      const set = (name: string, value: string | null) =>
        value === null ? control.removeAttribute(name) : control.setAttribute(name, value);
      set('aria-describedby', describedBy || null);
      set('aria-invalid', this.error() ? 'true' : null);
      set('aria-required', this.required() ? 'true' : null);
      set('readonly', this.readonly() ? '' : null);
      this.sync();
    });
  }

  /** Re-reads the control value; also called by CSS-independent paths (input, blur). */
  protected sync(): void {
    const control = this.control();
    this.isSelect.set(control instanceof HTMLSelectElement);
    // A date input always shows its dd/mm/aaaa mask, so its label must stay up.
    this.filled.set(!!control && (control.value !== '' || control.type === 'date'));
  }

  protected toggleReveal(): void {
    const control = this.control();
    if (!(control instanceof HTMLInputElement)) return;
    const next = !this.revealed();
    this.revealed.set(next);
    control.type = next ? 'text' : 'password';
  }

  private control(): HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement | null {
    return this.host.querySelector<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>(
      'input, textarea, select',
    );
  }
}
