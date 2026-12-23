import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  model,
  signal,
} from '@angular/core';
import { IonModal } from '@ionic/angular/ion-modal';
import { IonPopover } from '@ionic/angular/ion-popover';
import { AppIcon } from '../icon/icon.component';
import { AppDateTimePanel, PickerLabels } from './date-time-panel.component';
import { formatDateBr } from './date-utils';

export type PickerMode = 'sheet' | 'popover';

/** Touch and narrow screens get a bottom sheet; wide screens with a mouse get a popover. */
export function pickerMode(env: { coarse: boolean; wide: boolean }): PickerMode {
  return env.coarse || !env.wide ? 'sheet' : 'popover';
}

let nextId = 0;

/** Field-like trigger that opens the date + time panel (no ion-datetime). */
@Component({
  selector: 'app-date-time-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IonModal, IonPopover, AppIcon, AppDateTimePanel],
  styleUrl: './date-time-picker.component.scss',
  template: `
    <button
      type="button"
      class="trigger"
      [id]="triggerId"
      aria-haspopup="dialog"
      [attr.aria-expanded]="open()"
      [attr.aria-label]="ariaLabel() || null"
      (click)="onTrigger()"
    >
      <app-icon name="calendar" />
      <span class="trigger__text tabular" [class.trigger__text--placeholder]="!display()">
        {{ display() || placeholder() }}
      </span>
    </button>

    @if (mode() === 'sheet') {
      <ion-modal
        class="picker-sheet"
        [isOpen]="open()"
        [breakpoints]="[0, 1]"
        [initialBreakpoint]="1"
        (didDismiss)="open.set(false)"
      >
        <ng-template>
          <div class="picker-body">
            <app-date-time-panel
              [labels]="labels()"
              [date]="date()"
              (dateChange)="onDate($event)"
              [(time)]="time"
              [busyTimes]="busyTimes()"
              [blockedTimes]="blockedTimes()"
              [blockedDates]="blockedDates()"
              [min]="min()"
              [max]="max()"
              [showSlots]="!dateOnly()"
            />
            <button type="button" class="done" (click)="open.set(false)">{{ doneLabel() }}</button>
          </div>
        </ng-template>
      </ion-modal>
    } @else {
      <ion-popover
        class="picker-popover"
        [trigger]="triggerId"
        triggerAction="click"
        [isOpen]="open()"
        (didPresent)="open.set(true)"
        (didDismiss)="open.set(false)"
      >
        <ng-template>
          <div class="picker-body">
            <app-date-time-panel
              [labels]="labels()"
              [date]="date()"
              (dateChange)="onDate($event)"
              [(time)]="time"
              [busyTimes]="busyTimes()"
              [blockedTimes]="blockedTimes()"
              [blockedDates]="blockedDates()"
              [min]="min()"
              [max]="max()"
              [showSlots]="!dateOnly()"
            />
          </div>
        </ng-template>
      </ion-popover>
    }
  `,
})
export class AppDateTimePicker {
  readonly labels = input.required<PickerLabels>();
  readonly date = model<string | null>(null);
  readonly time = model<string | null>(null);
  /** Date only (dd/mm/aaaa): no slot grid, no time in the field. */
  readonly dateOnly = input(false, { transform: booleanAttribute });
  readonly placeholder = input('');
  readonly ariaLabel = input('');
  readonly doneLabel = input('OK');
  readonly busyTimes = input<string[]>([]);
  readonly blockedTimes = input<string[]>([]);
  readonly blockedDates = input<string[]>([]);
  readonly min = input<string | null>(null);
  readonly max = input<string | null>(null);

  protected readonly triggerId = `date-time-trigger-${nextId++}`;
  protected readonly open = signal(false);
  protected readonly mode = signal<PickerMode>(this.detectMode());

  protected readonly display = computed(() => {
    const date = this.date();
    if (!date) return '';
    return [formatDateBr(date), this.dateOnly() ? null : this.time()].filter(Boolean).join(' ');
  });

  constructor() {
    if (typeof matchMedia === 'function') {
      for (const query of ['(pointer: coarse)', '(min-width: 992px)']) {
        matchMedia(query).addEventListener?.('change', () => this.mode.set(this.detectMode()));
      }
    }
  }

  /** Date-only picker: choosing a day is the whole job, so close. */
  protected onDate(value: string | null): void {
    this.date.set(value);
    if (this.dateOnly() && value) this.open.set(false);
  }

  protected onTrigger(): void {
    if (this.mode() === 'sheet') this.open.set(true);
  }

  private detectMode(): PickerMode {
    if (typeof matchMedia !== 'function') return 'sheet';
    return pickerMode({
      coarse: matchMedia('(pointer: coarse)').matches,
      wide: matchMedia('(min-width: 992px)').matches,
    });
  }
}
