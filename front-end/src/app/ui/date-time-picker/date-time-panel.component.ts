import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  linkedSignal,
  model,
} from '@angular/core';
import { AppIcon } from '../icon/icon.component';
import {
  addDays,
  addMonths,
  daysInMonth,
  endOfWeek,
  formatTime,
  parseIso,
  startOfWeek,
  todayIso,
} from './date-utils';

export interface PickerLabels {
  calendar: string;
  slots: string;
  prevMonth: string;
  nextMonth: string;
  busy: string;
  blocked: string;
  today: string;
}

export type SlotState = 'free' | 'busy' | 'selected' | 'blocked';

interface DayCell {
  iso: string;
  day: number;
  selected: boolean;
  today: boolean;
  blocked: boolean;
  disabled: boolean;
}

/** Monthly calendar (7 columns, Sunday first) + 24 h slot grid. Keyboard: arrows, Home/End, PageUp/PageDown. */
@Component({
  selector: 'app-date-time-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppIcon],
  styleUrl: './date-time-panel.component.scss',
  template: `
    <section class="cal" [attr.aria-label]="labels().calendar">
      <header class="cal__header">
        <button
          type="button"
          class="cal__nav"
          [attr.aria-label]="labels().prevMonth"
          (click)="shiftMonth(-1)"
        >
          <app-icon name="chevron-left" />
        </button>
        <h3 class="cal__title" aria-live="polite">{{ title() }}</h3>
        <button
          type="button"
          class="cal__nav"
          [attr.aria-label]="labels().nextMonth"
          (click)="shiftMonth(1)"
        >
          <app-icon name="chevron-right" />
        </button>
      </header>
      <div class="cal__grid" role="grid" [attr.aria-label]="title()">
        <div class="cal__row" role="row">
          @for (name of weekdays(); track $index) {
            <span class="cal__weekday" role="columnheader">{{ name }}</span>
          }
        </div>
        @for (week of weeks(); track $index) {
          <div class="cal__row" role="row">
            @for (cell of week; track $index) {
              @if (cell) {
                <button
                  type="button"
                  role="gridcell"
                  class="cal__day"
                  [class.cal__day--selected]="cell.selected"
                  [class.cal__day--today]="cell.today"
                  [class.cal__day--blocked]="cell.blocked"
                  [attr.data-date]="cell.iso"
                  [attr.aria-selected]="cell.selected"
                  [attr.aria-current]="cell.today ? 'date' : null"
                  [attr.tabindex]="cell.iso === focusDate() ? 0 : -1"
                  [disabled]="cell.disabled"
                  (click)="selectDate(cell.iso)"
                  (keydown)="onKeydown($event)"
                >
                  <span class="tabular">{{ cell.day }}</span>
                  @if (cell.today) {
                    <span class="sr-only"> {{ labels().today }}</span>
                  }
                  @if (cell.blocked) {
                    <span class="sr-only"> {{ labels().blocked }}</span>
                  }
                </button>
              } @else {
                <span class="cal__empty" role="gridcell"></span>
              }
            }
          </div>
        }
      </div>
    </section>

    @if (date() && showSlots()) {
      <section class="slots tabular" [attr.aria-label]="labels().slots">
        @for (slot of slotList(); track slot.time) {
          <button
            type="button"
            class="slot"
            [attr.data-time]="slot.time"
            [attr.data-state]="slot.state"
            [attr.aria-pressed]="slot.state === 'selected'"
            [disabled]="slot.state === 'busy' || slot.state === 'blocked'"
            (click)="selectTime(slot.time)"
          >
            <span class="slot__time">{{ slot.time }}</span>
            @if (slot.state === 'busy') {
              <span class="slot__note">{{ labels().busy }}</span>
            } @else if (slot.state === 'blocked') {
              <span class="slot__note">{{ labels().blocked }}</span>
            }
          </button>
        }
      </section>
    }
  `,
})
export class AppDateTimePanel {
  readonly labels = input.required<PickerLabels>();
  /** Selected date, YYYY-MM-DD. */
  readonly date = model<string | null>(null);
  /** Selected time, HH:mm (24 h). */
  readonly time = model<string | null>(null);
  readonly busyTimes = input<string[]>([]);
  readonly blockedTimes = input<string[]>([]);
  readonly blockedDates = input<string[]>([]);
  readonly min = input<string | null>(null);
  readonly max = input<string | null>(null);
  /** False for date-only pickers: no slot grid. */
  readonly showSlots = input(true);
  readonly startHour = input(8);
  readonly endHour = input(18);
  readonly stepMinutes = input(30);
  readonly locale = input('pt-BR');
  /** Override of "today" (tests, vitrine). */
  readonly today = input(todayIso());

  protected readonly focusDate = linkedSignal(() => this.date() ?? this.today());

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);

  protected readonly title = computed(() =>
    new Intl.DateTimeFormat(this.locale(), { month: 'long', year: 'numeric' }).format(
      parseIso(this.focusDate()),
    ),
  );

  protected readonly weekdays = computed(() => {
    const fmt = new Intl.DateTimeFormat(this.locale(), { weekday: 'short' });
    const sunday = startOfWeek(this.today());
    return Array.from({ length: 7 }, (_, i) =>
      fmt.format(parseIso(addDays(sunday, i))).replace('.', ''),
    );
  });

  protected readonly weeks = computed<(DayCell | null)[][]>(() => {
    const first = this.focusDate().slice(0, 8) + '01';
    const lead = parseIso(first).getDay();
    const cells: (DayCell | null)[] = Array.from({ length: lead }, () => null);
    for (let day = 1; day <= daysInMonth(first); day++) {
      const iso = `${first.slice(0, 8)}${String(day).padStart(2, '0')}`;
      const blocked = this.blockedDates().includes(iso);
      const outside =
        (this.min() !== null && iso < this.min()!) || (this.max() !== null && iso > this.max()!);
      cells.push({
        iso,
        day,
        selected: iso === this.date(),
        today: iso === this.today(),
        blocked,
        disabled: blocked || outside,
      });
    }
    while (cells.length % 7) cells.push(null);
    return Array.from({ length: cells.length / 7 }, (_, w) => cells.slice(w * 7, w * 7 + 7));
  });

  protected readonly slotList = computed(() => {
    const list: { time: string; state: SlotState }[] = [];
    for (let m = this.startHour() * 60; m < this.endHour() * 60; m += this.stepMinutes()) {
      const time = formatTime(m);
      const state: SlotState = this.blockedTimes().includes(time)
        ? 'blocked'
        : this.busyTimes().includes(time)
          ? 'busy'
          : this.time() === time
            ? 'selected'
            : 'free';
      list.push({ time, state });
    }
    return list;
  });

  protected selectDate(iso: string): void {
    this.date.set(iso);
    this.focusDate.set(iso);
  }

  protected selectTime(time: string): void {
    const slot = this.slotList().find((s) => s.time === time);
    if (slot && (slot.state === 'free' || slot.state === 'selected')) this.time.set(time);
  }

  protected shiftMonth(delta: number): void {
    this.focusDate.update((d) => addMonths(d, delta));
  }

  protected onKeydown(event: KeyboardEvent): void {
    const current = this.focusDate();
    const next: Record<string, string> = {
      ArrowLeft: addDays(current, -1),
      ArrowRight: addDays(current, 1),
      ArrowUp: addDays(current, -7),
      ArrowDown: addDays(current, 7),
      Home: startOfWeek(current),
      End: endOfWeek(current),
      PageUp: addMonths(current, event.shiftKey ? -12 : -1),
      PageDown: addMonths(current, event.shiftKey ? 12 : 1),
    };
    const target = next[event.key];
    if (!target) return;
    event.preventDefault();
    this.focusDate.set(target);
    afterNextRender(
      () => this.host.querySelector<HTMLElement>(`[data-date="${target}"]`)?.focus(),
      { injector: this.injector },
    );
  }
}
