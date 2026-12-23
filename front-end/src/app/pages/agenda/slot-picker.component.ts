import {
  ChangeDetectionStrategy,
  Component,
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
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { SchedulingService } from './scheduling.service';
import { addDays, startOfDayUtc, timeInZone } from './scheduling-rules';

/** Free slots of one clinician and service on one day, straight from GET /availability. */
@Component({
  selector: 'app-slot-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, AppEmptyState, AppErrorState, AppSkeletonList],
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

  readonly unitId = input.required<string>();
  readonly clinicianId = input.required<string>();
  readonly serviceId = input.required<string>();
  /** yyyy-MM-dd in the unit time zone. */
  readonly date = input.required<string>();
  readonly selected = input<string | null>(null);
  /** Bump to force a reload (after a 409). */
  readonly reloadKey = input(0);
  readonly picked = output<string>();
  /** Emits the available slots after each load so the parent can drop a stale choice. */
  readonly loaded = output<string[]>();

  protected readonly slots = signal<SlotResponse[]>([]);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  private zone = 'America/Sao_Paulo';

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

  protected time(slot: SlotResponse): string {
    return timeInZone(slot.startsAt, this.zone);
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.failed.set(false);
    const zone = await this.scheduling.timeZoneOf(this.unitId());
    this.zone = zone;
    const day = this.date();
    const result = await this.scheduling.availability(
      this.unitId(),
      this.clinicianId(),
      this.serviceId(),
      startOfDayUtc(day, zone),
      startOfDayUtc(addDays(day, 1), zone),
    );
    if (result.ok) {
      this.slots.set(result.data.slots);
      this.loaded.emit(result.data.slots.map((s) => s.startsAt));
    } else {
      this.failed.set(true);
    }
    this.loading.set(false);
  }
}
