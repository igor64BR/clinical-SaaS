import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import type { SlotResponse } from '../../api/generated/types.gen';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppTimeField } from '../../ui/time-field/time-field.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { PatientSchedulingService } from '../patient-scheduling/patient-scheduling.service';
import { SchedulingService } from './scheduling.service';
import { timeInZone } from './scheduling-rules';

/** Free slots of one clinician and service on one day, straight from GET /availability. */
@Component({
  selector: 'app-slot-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, AppEmptyState, AppErrorState, AppSkeletonList, AppTimeField],
  styles: `
    .slots {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(88px, 1fr));
      gap: var(--app-space-2);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    button {
      width: 100%;
      min-height: 44px;
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
      background: transparent;
      color: var(--app-color-text);
      font: inherit;
      font-variant-numeric: tabular-nums;
      cursor: pointer;
    }
    button[aria-pressed='true'] {
      border-color: var(--app-color-accent);
      background: var(--app-color-primary-subtle);
      font-weight: 600;
    }
    button:focus-visible {
      outline: 2px solid var(--app-color-focus);
      outline-offset: 2px;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      @if (failed()) {
        <app-error-state (retry)="load()" />
      } @else if (loading()) {
        <app-skeleton-list [rows]="2" />
      } @else if (!slots().length) {
        <app-empty-state icon="clock" [title]="t('agenda.slots.empty')" />
      } @else if (wheel()) {
        <app-time-field
          [times]="times()"
          [value]="selectedTime()"
          [hourLabel]="t('agenda.slots.hour')"
          [minuteLabel]="t('agenda.slots.minute')"
          [ariaLabel]="t('agenda.slots.time')"
          [listLabel]="t('agenda.slots.label')"
          [invalidLabel]="t('agenda.slots.unavailable')"
          (valueChange)="pickTime($event)"
        />
      } @else {
        <ul class="slots" [attr.aria-label]="t('agenda.slots.label')">
          @for (slot of slots(); track slot.startsAt) {
            <li>
              <button
                type="button"
                [attr.aria-pressed]="slot.startsAt === selected()"
                (click)="picked.emit(slot.startsAt)"
              >
                {{ time(slot) }}
              </button>
            </li>
          }
        </ul>
      }
    </ng-container>
  `,
})
export class SlotPicker {
  private readonly scheduling = inject(SchedulingService);
  private readonly selfScheduling = inject(PatientSchedulingService);

  readonly unitId = input.required<string>();
  readonly clinicianId = input.required<string>();
  readonly serviceId = input.required<string>();
  /** yyyy-MM-dd in the unit time zone. */
  readonly date = input.required<string>();
  readonly selected = input<string | null>(null);
  /** Time field (roller on phones, typed HH:mm on desktop) instead of a button grid. Only free times are accepted. */
  readonly wheel = input(false, { transform: booleanAttribute });
  /** Bump to force a reload (after a 409). */
  readonly reloadKey = input(0);
  /** Patient mode: reads /me/availability (a patient cannot read the unit or the staff agenda). */
  readonly self = input(false, { transform: booleanAttribute });
  /** Unit time zone when the caller already knows it (skips the unit lookup). */
  readonly zoneId = input<string | null>(null);
  readonly picked = output<string>();
  /** Emits the available slots after each load so the parent can drop a stale choice. */
  readonly loaded = output<string[]>();

  protected readonly slots = signal<SlotResponse[]>([]);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  private readonly zone = signal('America/Sao_Paulo');

  constructor() {
    effect(() => {
      this.unitId();
      this.clinicianId();
      this.serviceId();
      this.date();
      this.reloadKey();
      untracked(() => void this.load());
    });
  }

  /** Free times as `HH:mm` in the unit zone. */
  protected readonly times = computed(() => this.slots().map((s) => this.time(s)));
  protected readonly selectedTime = computed(() => {
    const current = this.slots().find((s) => s.startsAt === this.selected());
    return current ? this.time(current) : null;
  });

  protected pickTime(time: string | null): void {
    const slot = this.slots().find((s) => this.time(s) === time);
    if (slot) this.picked.emit(slot.startsAt);
  }

  protected time(slot: SlotResponse): string {
    return timeInZone(slot.startsAt, this.zone());
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.failed.set(false);
    const day = this.date();
    let zone = this.zoneId();
    let result: { ok: boolean; slots: SlotResponse[]; zone?: string };
    if (this.self()) {
      const outcome = await this.selfScheduling.availability(
        this.unitId(),
        this.clinicianId(),
        this.serviceId(),
        day,
      );
      result = outcome.ok
        ? { ok: true, slots: outcome.data.slots, zone: outcome.data.timeZone }
        : { ok: false, slots: [] };
    } else {
      zone ??= await this.scheduling.timeZoneOf(this.unitId());
      const outcome = await this.scheduling.availability(
        this.unitId(),
        this.clinicianId(),
        this.serviceId(),
        // Availability takes local dates (inclusive), not instants.
        day,
        day,
      );
      result = outcome.ok ? { ok: true, slots: outcome.data.slots } : { ok: false, slots: [] };
    }
    this.zone.set(zone ?? result.zone ?? this.zone());
    if (result.ok) {
      this.slots.set(result.slots);
      this.loaded.emit(result.slots.map((s) => s.startsAt));
      // A roller always shows a value: start on the first free time so the screen never reads blank.
      const first = result.slots[0];
      if (this.wheel() && first && !result.slots.some((s) => s.startsAt === this.selected()))
        this.picked.emit(first.startsAt);
    } else {
      this.failed.set(true);
    }
    this.loading.set(false);
  }
}
