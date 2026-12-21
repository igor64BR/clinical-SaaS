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
      <label class="field__label" [id]="labelId" (click)="focusControl()">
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
  protected readonly errorId = `field-error-${this.uid}`;

  constructor() {
    afterRenderEffect(() => {
      const control = this.control();
      if (!control) return;
      const describedBy = [this.hint() && this.hintId, this.error() && this.errorId]
        .filter(Boolean)
        .join(' ');
      const set = (name: string, value: string | null) =>
        value === null ? control.removeAttribute(name) : control.setAttribute(name, value);
      set('aria-label', this.label());
      set('aria-describedby', describedBy || null);
      set('aria-invalid', this.error() ? 'true' : null);
      set('aria-required', this.required() ? 'true' : null);
      set('readonly', this.readonly() ? '' : null);
    });
  }

  protected focusControl(): void {
    const control = this.control() as (HTMLElement & { setFocus?: () => Promise<void> }) | null;
    if (control?.setFocus) void control.setFocus();
    else control?.focus();
  }

  private control(): HTMLElement | null {
    return this.host.querySelector<HTMLElement>(CONTROL_SELECTOR);
  }
}
