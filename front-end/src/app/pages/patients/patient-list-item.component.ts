import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PatientSummary } from '../../api/generated/types.gen';
import { AppIcon } from '../../ui/icon/icon.component';
import { ageOn, displayName, formatBirthDate, isMinorBirth } from './patient-rules';

/** First and last word initials of the displayed name. */
export function initials(name: string): string {
  const words = name.trim().split(/\s+/).filter(Boolean);
  if (!words.length) return '';
  const first = words[0][0];
  const last = words.length > 1 ? words[words.length - 1][0] : '';
  return (first + last).toUpperCase();
}

/** Entry shown as a card: a list summary, or a guardian link (no birth date known). */
export type PatientListEntry = Pick<PatientSummary, 'id' | 'fullName' | 'socialName'> & {
  birthDate: string | null;
};

/**
 * Floating card for one patient (Gate 2: variant A). Also used for guardians on the record.
 * Projected content renders in a footer inside the card, below the main button.
 */
@Component({
  selector: 'app-patient-list-item',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, AppIcon],
  styles: `
    :host {
      display: block;
    }
    .card {
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      color: var(--app-color-text);
      box-shadow: var(--app-shadow-floating);
    }
    .item {
      display: flex;
      align-items: center;
      gap: var(--app-space-3);
      width: 100%;
      min-height: 64px;
      padding: var(--app-space-3) var(--app-space-4);
      border: 0;
      border-radius: var(--app-radius-lg);
      background: transparent;
      color: inherit;
      font: inherit;
      text-align: left;
      cursor: pointer;
    }
    .footer {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--app-space-2);
      padding: 0 var(--app-space-4) var(--app-space-3);
    }
    .footer:empty {
      display: none;
    }
    .item:focus-visible {
      outline: 2px solid var(--app-color-focus);
      outline-offset: 2px;
    }
    .avatar {
      display: grid;
      flex: none;
      place-items: center;
      width: 40px;
      height: 40px;
      border-radius: 50%;
      background: var(--app-color-primary-subtle);
      color: var(--app-color-on-primary-subtle);
      font-size: var(--app-font-caption);
      font-weight: 600;
    }
    .body {
      flex: 1;
      min-width: 0;
    }
    .item__name {
      display: block;
      margin: 0;
      font-weight: 600;
      line-height: 1.35;
      overflow-wrap: anywhere;
    }
    .item__civil {
      display: block;
      overflow-wrap: anywhere;
      font-size: var(--app-font-caption);
      color: var(--app-color-text-muted);
      font-weight: 400;
    }
    /* Inline with the name: shares the baseline and wraps with it, no indent of its own. */
    .badge {
      display: inline-block;
      margin-left: var(--app-space-2);
      padding: 0 var(--app-space-2);
      border: 1px solid var(--app-status-info-border);
      border-radius: var(--app-radius-pill);
      background: var(--app-status-info-bg);
      color: var(--app-status-info-fg);
      font-size: var(--app-font-caption);
      font-weight: 500;
      line-height: 1.4;
      vertical-align: baseline;
      white-space: nowrap;
    }
    /* Last word + badge never split: the badge wraps with the name, never alone or indented. */
    .item__tail {
      white-space: nowrap;
    }
    .meta {
      display: block;
      margin: 2px 0 0;
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
      font-variant-numeric: tabular-nums;
    }
    .chevron {
      flex: none;
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <div class="card">
        <button type="button" class="item" (click)="activate.emit(patient())">
          <span class="avatar" aria-hidden="true">{{ avatar() }}</span>
          <span class="body">
            <span class="item__name">
              @if (minor()) {
                {{ nameHead() }}
                <span class="item__tail" data-name-tail
                  >{{ nameTail()
                  }}<span class="badge" data-minor-badge>{{ t('patients.minor') }}</span></span
                >
              } @else {
                {{ name() }}
              }
            </span>
            @if (civil()) {
              <span class="item__civil">{{ civil() }}</span>
            }
            @if (patient().birthDate) {
              <span class="meta">{{ t('patients.listMeta', { age: age(), birth: birth() }) }}</span>
            }
          </span>
          <app-icon class="chevron" name="chevron-right" [size]="20" aria-hidden="true" />
        </button>
        <div class="footer"><ng-content /></div>
      </div>
    </ng-container>
  `,
})
export class PatientListItem {
  readonly patient = input.required<PatientListEntry>();
  readonly activate = output<PatientListEntry>();

  protected readonly name = computed(() => displayName(this.patient()));
  protected readonly nameHead = computed(() => this.name().replace(/\s*\S+\s*$/, ''));
  protected readonly nameTail = computed(() => this.name().trim().split(/\s+/).at(-1) ?? '');
  protected readonly civil = computed(() =>
    this.patient().socialName?.trim() ? this.patient().fullName : '',
  );
  protected readonly avatar = computed(() => initials(this.name()));
  protected readonly minor = computed(() => isMinorBirth(this.patient().birthDate ?? ''));
  protected readonly age = computed(() => ageOn(this.patient().birthDate ?? '') ?? '');
  protected readonly birth = computed(() => formatBirthDate(this.patient().birthDate ?? ''));
}
