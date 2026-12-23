import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  model,
} from '@angular/core';

export interface SegmentedOption {
  value: string;
  label: string;
}

/** Exclusive choice of 2 to 4 options (radiogroup). Arrows move and select. */
@Component({
  selector: 'app-segmented',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './segmented.component.scss',
  template: `
    <div class="seg" role="radiogroup" [attr.aria-label]="ariaLabel()">
      @for (o of options(); track o.value) {
        <button
          type="button"
          role="radio"
          class="seg__option"
          [attr.data-value]="o.value"
          [attr.aria-checked]="o.value === value()"
          [attr.tabindex]="o.value === value() ? 0 : -1"
          (click)="value.set(o.value)"
          (keydown)="onKey($event)"
        >
          {{ o.label }}
        </button>
      }
    </div>
  `,
})
export class AppSegmented {
  readonly options = input.required<SegmentedOption[]>();
  readonly value = model.required<string>();
  readonly ariaLabel = input('');
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected onKey(event: KeyboardEvent): void {
    const step = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[event.key];
    if (!step) return;
    event.preventDefault();
    const list = this.options();
    const index = list.findIndex((o) => o.value === this.value());
    const next = list[(index + step + list.length) % list.length];
    this.value.set(next.value);
    queueMicrotask(() =>
      this.host.querySelector<HTMLElement>(`[data-value="${next.value}"]`)?.focus(),
    );
  }
}
