import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterRenderEffect,
  inject,
  input,
} from '@angular/core';
import { AppFieldError } from '../field-error/field-error.component';

let nextId = 0;
const CONTROL_SELECTOR = 'ion-input, ion-select, ion-textarea, input, select, textarea';

/**
 * Field pattern: label above the box, optional hint, error (icon + text), required marker, read-only.
 * Project one control (ion-input, ion-select, ion-textarea, native input). Texts come translated.
 */
@Component({
  selector: 'app-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppFieldError],
  styleUrl: './field.component.scss',
  template: `
    <div class="field" [class.field--readonly]="readonly()" [class.field--invalid]="!!error()">
      <label class="field__label" [id]="labelId" [attr.for]="controlId">
        {{ label() }}
        @if (required()) {
          <span class="field__required" aria-hidden="true">*</span>
          @if (requiredLabel()) {
            <span class="sr-only">({{ requiredLabel() }})</span>
          }
        }
      </label>
      <ng-content />
      @if (hint()) {
        <p class="field__hint" [id]="hintId">{{ hint() }}</p>
      }
      @if (error()) {
        <app-field-error [id]="errorId" [message]="error()" />
      }
    </div>
  `,
})
export class AppField {
  readonly label = input.required<string>();
  readonly hint = input('');
  readonly error = input('');
  readonly required = input(false);
  /** Text read by screen readers for the required marker, e.g. "obrigatorio". */
  readonly requiredLabel = input('');
  readonly readonly = input(false);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly uid = nextId++;
  protected readonly labelId = `field-label-${this.uid}`;
  protected readonly hintId = `field-hint-${this.uid}`;
  protected readonly controlId = `field-control-${this.uid}`;
  protected readonly errorId = `field-error-${this.uid}`;

  constructor() {
    afterRenderEffect(() => {
      const control = this.control();
      if (!control) return;
      const attrs = {
        label: this.label(),
        describedBy: [this.hint() && this.hintId, this.error() && this.errorId]
          .filter(Boolean)
          .join(' '),
        invalid: !!this.error(),
        required: this.required(),
        readonly: this.readonly(),
      };
      // Ionic inputs render their native <input> after hydration: name that one, not the host.
      const ready = (control as HTMLElement & { componentOnReady?: () => Promise<unknown> })
        .componentOnReady;
      this.apply(control, attrs);
      if (ready) void ready.call(control).then(() => this.apply(control, attrs));
    });
  }

  private apply(
    host: HTMLElement,
    a: {
      label: string;
      describedBy: string;
      invalid: boolean;
      required: boolean;
      readonly: boolean;
    },
  ): void {
    // ion-select keeps a hidden aux input: the name belongs on the select host, which forwards it.
    const native = host.querySelector<HTMLElement>('input:not([type="hidden"]), textarea');
    const target = native ?? host;
    if (!target.id) target.id = native ? `${this.controlId}-native` : this.controlId;
    const set = (name: string, value: string | null) =>
      value === null ? target.removeAttribute(name) : target.setAttribute(name, value);
    if (native) host.removeAttribute('aria-label');
    set('aria-label', a.label);
    set('aria-describedby', a.describedBy || null);
    set('aria-invalid', a.invalid ? 'true' : null);
    set('aria-required', a.required ? 'true' : null);
    set('readonly', a.readonly ? '' : null);
  }

  private control(): HTMLElement | null {
    return this.host.querySelector<HTMLElement>(CONTROL_SELECTOR);
  }
}
