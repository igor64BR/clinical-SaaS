import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterRenderEffect,
  computed,
  inject,
  input,
  model,
} from '@angular/core';
import { hoursOf, minutesOf, stepIndex, withHour, withMinute } from './time-wheel-rules';

export const WHEEL_ITEM_PX = 44;
let nextId = 0;

/**
 * Hour and minute rollers (scroll-snap). Gets only free times, so nothing else can be chosen.
 * Each column is a listbox: arrows, Home/End and PageUp/PageDown move; a scroll settles on one item.
 */
@Component({
  selector: 'app-time-wheel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './time-wheel.component.scss',
  template: `
    <div class="wheel" role="group" [attr.aria-label]="ariaLabel()">
      <div class="wheel__band" aria-hidden="true"></div>
      @for (col of columns(); track col.kind) {
        <div
          class="wheel__col"
          role="listbox"
          tabindex="0"
          [attr.data-col]="col.kind"
          [attr.aria-label]="col.label"
          [attr.aria-activedescendant]="col.activeId"
          (keydown)="onKey($event, col.kind)"
          (click)="onClick($event, col.kind)"
          (scroll)="onScroll($event, col.kind)"
        >
          @for (item of col.items; track item) {
            <div
              class="wheel__item tabular"
              role="option"
              [id]="col.prefix + item"
              [attr.data-value]="item"
              [attr.aria-selected]="item === col.selected"
            >
              {{ item }}
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class AppTimeWheel {
  /** Free times, `HH:mm`. */
  readonly times = input.required<string[]>();
  readonly value = model<string | null>(null);
  readonly hourLabel = input.required<string>();
  readonly minuteLabel = input.required<string>();
  readonly ariaLabel = input.required<string>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly uid = nextId++;
  private readonly timers = new Map<string, ReturnType<typeof setTimeout>>();

  protected readonly columns = computed(() => {
    const times = this.times();
    const hours = hoursOf(times);
    const value = this.value();
    const hour = value?.slice(0, 2) ?? hours[0] ?? '';
    const minutes = minutesOf(times, hour);
    const prefix = `wheel-${this.uid}-`;
    return [
      {
        kind: 'hour' as const,
        label: this.hourLabel(),
        items: hours,
        selected: hour,
        prefix: `${prefix}h-`,
        activeId: hour ? `${prefix}h-${hour}` : null,
      },
      {
        kind: 'minute' as const,
        label: this.minuteLabel(),
        items: minutes,
        selected: value?.slice(3) ?? '',
        prefix: `${prefix}m-`,
        activeId: value ? `${prefix}m-${value.slice(3)}` : null,
      },
    ];
  });

  constructor() {
    afterRenderEffect(() => {
      for (const col of this.columns()) this.scrollTo(col.kind, col.items.indexOf(col.selected));
    });
  }

  protected pick(kind: 'hour' | 'minute', item: string): void {
    const times = this.times();
    const next =
      kind === 'hour'
        ? withHour(times, this.value(), item)
        : withMinute(times, this.value() ?? withHour(times, null, hoursOf(times)[0]), item);
    if (next && next !== this.value()) this.value.set(next);
  }

  /** Delegated: options are reached by keyboard through the listbox, the click is the pointer path. */
  protected onClick(event: MouseEvent, kind: 'hour' | 'minute'): void {
    const value = (event.target as HTMLElement).closest<HTMLElement>('[role="option"]')?.dataset[
      'value'
    ];
    if (value) this.pick(kind, value);
  }

  protected onKey(event: KeyboardEvent, kind: 'hour' | 'minute'): void {
    const col = this.columns().find((c) => c.kind === kind)!;
    const index = stepIndex(
      event.key,
      Math.max(0, col.items.indexOf(col.selected)),
      col.items.length,
    );
    if (index === null || !col.items.length) return;
    event.preventDefault();
    this.pick(kind, col.items[index]);
  }

  /** Scroll settled (no event for 90 ms): the item under the band becomes the value. */
  protected onScroll(event: Event, kind: 'hour' | 'minute'): void {
    const el = event.target as HTMLElement;
    clearTimeout(this.timers.get(kind));
    this.timers.set(
      kind,
      setTimeout(() => {
        const col = this.columns().find((c) => c.kind === kind)!;
        const item = col.items[Math.round(el.scrollTop / WHEEL_ITEM_PX)];
        if (item) this.pick(kind, item);
      }, 90),
    );
  }

  private scrollTo(kind: string, index: number): void {
    const el = this.host.querySelector<HTMLElement>(`[data-col="${kind}"]`);
    if (!el || index < 0) return;
    const top = index * WHEEL_ITEM_PX;
    if (Math.abs(el.scrollTop - top) > 1)
      // Instant on purpose: a smooth scroll fires events mid-flight and the settle handler would read them as a user choice.
      el.scrollTo({ top, behavior: 'instant' });
  }
}
