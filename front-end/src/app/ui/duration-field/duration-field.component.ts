import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterRenderEffect,
  DestroyRef,
  computed,
  forwardRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Viewport } from '../../core/navigation/viewport';
import { AppTextField } from '../text-field/text-field.component';
import { WHEEL_ITEM_PX } from '../time-wheel/time-wheel.component';
import { stepIndex } from '../time-wheel/time-wheel-rules';
import { DURATION_UNITS, DurationUnit, amountsFor, clampHours, splitHours } from './duration-rules';

let nextId = 0;

/**
 * Whole-hour duration inside [min, max] (D-64 breakpoint): amount + unit rollers on touch,
 * typed amount + unit select on desktop. Nothing outside the range can be picked.
 */
@Component({
  selector: 'app-duration-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppTextField],
  styleUrl: '../time-wheel/time-wheel.component.scss',
  styles: `
    .duration {
      display: grid;
      gap: var(--app-space-2);
      margin: 0;
      padding: 0;
      border: 0;
    }
    .duration__label {
      padding: 0;
      margin-block-end: var(--app-space-2);
      font-weight: 600;
    }
    /* Room for the outlined fields' floating labels. */
    .duration__row {
      margin-block-start: var(--app-space-2);
    }
    .duration__hint {
      margin: 0;
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
    .wheel--disabled {
      opacity: 0.5;
      pointer-events: none;
    }
    .duration__row {
      display: grid;
      grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
      gap: var(--app-space-3);
      max-width: 360px;
    }
  `,
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => AppDurationField), multi: true },
  ],
  template: `
    <fieldset class="duration">
      <legend class="duration__label">{{ label() }}</legend>
      @if (desktop()) {
        <div class="duration__row">
          <app-text-field [label]="amountLabel()">
            <input
              type="number"
              inputmode="numeric"
              step="1"
              [min]="amounts()[0]"
              [max]="amounts()[amounts().length - 1]"
              [value]="split().amount"
              [disabled]="disabled()"
              (change)="type($any($event.target))"
              (blur)="touch()"
            />
          </app-text-field>
          <app-text-field [label]="unitLabel()">
            <select
              [disabled]="disabled()"
              (change)="setUnit($any($event.target).value)"
              (blur)="touch()"
            >
              @for (u of units; track u) {
                <option [value]="u" [selected]="u === split().unit">{{ unitNames()[u] }}</option>
              }
            </select>
          </app-text-field>
        </div>
      } @else {
        <div class="wheel" [class.wheel--disabled]="disabled()" (focusout)="touch()">
          <div class="wheel__band" aria-hidden="true"></div>
          @for (col of columns(); track col.kind) {
            <div
              class="wheel__col"
              role="listbox"
              [attr.tabindex]="disabled() ? -1 : 0"
              [attr.aria-disabled]="disabled()"
              [attr.data-col]="col.kind"
              [attr.aria-label]="col.label"
              [attr.aria-activedescendant]="col.prefix + col.selected"
              (keydown)="onKey($event, col.kind)"
              (click)="onClick($event, col.kind)"
              (scroll)="onScroll($event, col.kind)"
            >
              @for (item of col.items; track item.value) {
                <div
                  class="wheel__item tabular"
                  role="option"
                  [id]="col.prefix + item.value"
                  [attr.data-value]="item.value"
                  [attr.aria-selected]="item.value === col.selected"
                >
                  {{ item.text }}
                </div>
              }
            </div>
          }
        </div>
      }
      @if (hint()) {
        <p class="duration__hint">{{ hint() }}</p>
      }
    </fieldset>
  `,
})
export class AppDurationField implements ControlValueAccessor {
  readonly label = input.required<string>();
  readonly hint = input('');
  readonly amountLabel = input.required<string>();
  readonly unitLabel = input.required<string>();
  /** Display names per unit, e.g. { hours: 'horas', days: 'dias' }. */
  readonly unitNames = input.required<Record<DurationUnit, string>>();
  readonly min = input(0);
  readonly max = input(168);

  protected readonly units = DURATION_UNITS;
  protected readonly desktop = inject(Viewport).desktop;
  protected readonly disabled = signal(false);
  /** Unit the user is working in; a value only re-splits when it comes from outside. */
  private readonly unit = signal<DurationUnit>('hours');
  private readonly hours = signal(0);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly prefix = `duration-${nextId++}-`;
  private readonly timers = new Map<string, ReturnType<typeof setTimeout>>();
  private onChange: (value: number) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  protected readonly split = computed(() => {
    const unit = this.unit();
    return { unit, amount: unit === 'days' ? this.hours() / 24 : this.hours() };
  });
  protected readonly amounts = computed(() => amountsFor(this.unit(), this.min(), this.max()));
  protected readonly columns = computed(() => [
    {
      kind: 'amount' as const,
      label: this.amountLabel(),
      items: this.amounts().map((a) => ({ value: String(a), text: String(a) })),
      selected: String(this.split().amount),
      prefix: `${this.prefix}a-`,
    },
    {
      kind: 'unit' as const,
      label: this.unitLabel(),
      items: this.units.map((u) => ({ value: u, text: this.unitNames()[u] })),
      selected: this.unit() as string,
      prefix: `${this.prefix}u-`,
    },
  ]);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.timers.forEach((t) => clearTimeout(t)));
    afterRenderEffect(() => {
      if (this.desktop()) return;
      for (const col of this.columns())
        this.scrollTo(
          col.kind,
          col.items.findIndex((i) => i.value === col.selected),
        );
    });
  }

  writeValue(value: unknown): void {
    const hours = clampHours(Number(value ?? this.min()), 'hours', this.min(), this.max());
    const { unit } = splitHours(hours);
    this.unit.set(unit);
    this.hours.set(hours);
  }

  registerOnChange(fn: (value: number) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
  }

  protected touch(): void {
    this.onTouched();
  }

  /** Converts, keeping the time: 24 hours become 1 day; 36 hours round to the nearest day. */
  protected setUnit(unit: DurationUnit): void {
    if (unit === this.unit() || this.disabled()) return;
    const amount = unit === 'days' ? Math.round(this.hours() / 24) : this.hours();
    this.unit.set(unit);
    this.emit(clampHours(amount, unit, this.min(), this.max()));
  }

  protected setAmount(amount: number): void {
    if (this.disabled()) return;
    this.emit(clampHours(amount, this.unit(), this.min(), this.max()));
  }

  protected type(el: HTMLInputElement): void {
    // An emptied field keeps the last value instead of silently becoming 0.
    if (!Number.isNaN(el.valueAsNumber)) this.setAmount(el.valueAsNumber);
    // The clamped value may differ from what was typed (200 -> 168): show it.
    el.value = String(this.split().amount);
  }

  private emit(hours: number): void {
    if (hours === this.hours()) return;
    this.hours.set(hours);
    this.onChange(hours);
  }

  private pick(kind: 'amount' | 'unit', value: string): void {
    if (kind === 'unit') this.setUnit(value as DurationUnit);
    else this.setAmount(Number(value));
  }

  protected onClick(event: MouseEvent, kind: 'amount' | 'unit'): void {
    const value = (event.target as HTMLElement).closest<HTMLElement>('[role="option"]')?.dataset[
      'value'
    ];
    if (value) this.pick(kind, value);
  }

  protected onKey(event: KeyboardEvent, kind: 'amount' | 'unit'): void {
    const col = this.columns().find((c) => c.kind === kind)!;
    const current = Math.max(
      0,
      col.items.findIndex((i) => i.value === col.selected),
    );
    const index = stepIndex(event.key, current, col.items.length);
    if (index === null || !col.items.length) return;
    event.preventDefault();
    this.pick(kind, col.items[index].value);
  }

  /** Scroll settled (no event for 90 ms): the item under the band becomes the value. */
  protected onScroll(event: Event, kind: 'amount' | 'unit'): void {
    const el = event.target as HTMLElement;
    clearTimeout(this.timers.get(kind));
    this.timers.set(
      kind,
      setTimeout(() => {
        const col = this.columns().find((c) => c.kind === kind)!;
        const item = col.items[Math.round(el.scrollTop / WHEEL_ITEM_PX)];
        if (item && item.value !== col.selected) this.pick(kind, item.value);
      }, 90),
    );
  }

  private scrollTo(kind: string, index: number): void {
    const el = this.host.querySelector<HTMLElement>(`[data-col="${kind}"]`);
    if (!el || index < 0) return;
    const top = index * WHEEL_ITEM_PX;
    if (Math.abs(el.scrollTop - top) > 1) el.scrollTo({ top, behavior: 'instant' });
  }
}
