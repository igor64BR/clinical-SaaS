import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PatientSummary } from '../../api/generated/types.gen';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { displayName, formatBirthDate, isMinorBirth } from './patient-rules';
import { PatientsService } from './patients.service';

const DEBOUNCE_MS = 300;
const MIN_TERM = 3;
const MAX_SHOWN = 6;

/** Picks an existing adult patient as legal guardian, or asks the parent to register a new one. */
@Component({
  selector: 'app-guardian-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonButton, AppTextField, AppIcon],
  styles: `
    :host {
      display: block;
    }
    .block {
      display: grid;
      gap: var(--app-space-3);
      padding: var(--app-space-4);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    h2 {
      margin: 0;
      font-size: var(--app-font-body);
      font-weight: 600;
    }
    .hint,
    .error {
      margin: 0;
      font-size: var(--app-font-caption);
    }
    .hint {
      color: var(--app-color-text-muted);
    }
    .error {
      color: var(--app-status-critical-fg);
    }
    ul {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li button {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      width: 100%;
      min-height: 48px;
      padding: var(--app-space-3) var(--app-space-4);
      border: 0;
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
      color: var(--app-color-text);
      font: inherit;
      text-align: left;
      cursor: pointer;
    }
    li small {
      color: var(--app-color-text-muted);
    }
    .chosen {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
    }
    .chosen strong {
      overflow-wrap: anywhere;
    }
  `,
  template: `
    <section class="block" *transloco="let t" [attr.aria-label]="t('patients.guardian.title')">
      <h2>{{ t('patients.guardian.title') }}</h2>
      @if (selected(); as chosen) {
        <div class="chosen">
          <span>
            <app-icon name="check" />
            <strong>{{ name(chosen) }}</strong>
          </span>
          <ion-button fill="clear" size="small" (click)="clear()">
            {{ t('patients.guardian.change') }}
          </ion-button>
        </div>
      } @else {
        <p class="hint">{{ t(hintKey()) }}</p>
        <app-text-field [label]="t('patients.guardian.search')" [error]="error()">
          <input type="search" [value]="term()" (input)="onInput($any($event.target).value)" />
        </app-text-field>
        @if (searching()) {
          <p class="hint" role="status">{{ t('common.loading') }}</p>
        } @else if (results().length) {
          <ul>
            @for (patient of results(); track patient.id) {
              <li>
                <button type="button" (click)="choose(patient)">
                  {{ name(patient) }}
                  <small>{{ birth(patient) }}</small>
                </button>
              </li>
            }
          </ul>
        } @else if (searched()) {
          <p class="hint" role="status">{{ t('patients.guardian.noResult') }}</p>
        }
        @if (canRegister()) {
          <ion-button fill="outline" (click)="register.emit()">
            {{ t('patients.guardian.register') }}
          </ion-button>
        }
      }
    </section>
  `,
})
export class GuardianPicker {
  readonly selected = model<PatientSummary | null>(null);
  /** Server or form error for the block, already translated. */
  readonly error = input('');
  readonly canRegister = input(true);
  /** Patient that cannot be their own guardian. */
  readonly excludeId = input<string | null>(null);
  readonly register = output<void>();

  private readonly patients = inject(PatientsService);
  private timer: ReturnType<typeof setTimeout> | undefined;
  private sequence = 0;

  protected readonly term = signal('');
  protected readonly results = signal<PatientSummary[]>([]);
  protected readonly searching = signal(false);
  protected readonly searched = signal(false);

  protected hintKey(): string {
    return 'patients.guardian.hint';
  }

  protected name(patient: PatientSummary): string {
    return displayName(patient);
  }

  protected birth(patient: PatientSummary): string {
    return formatBirthDate(patient.birthDate);
  }

  protected onInput(value: string): void {
    this.term.set(value);
    clearTimeout(this.timer);
    const term = value.trim();
    if (term.length < MIN_TERM) {
      this.results.set([]);
      this.searched.set(false);
      return;
    }
    this.timer = setTimeout(() => void this.run(term), DEBOUNCE_MS);
  }

  protected choose(patient: PatientSummary): void {
    this.selected.set(patient);
    this.results.set([]);
    this.term.set('');
    this.searched.set(false);
  }

  protected clear(): void {
    this.selected.set(null);
  }

  private async run(term: string): Promise<void> {
    const mine = ++this.sequence;
    this.searching.set(true);
    const result = await this.patients.search(term);
    if (mine !== this.sequence) return;
    this.searching.set(false);
    this.searched.set(true);
    this.results.set(
      result.ok
        ? result.data.items
            .filter((p) => p.id !== this.excludeId() && !isMinorBirth(p.birthDate))
            .slice(0, MAX_SHOWN)
        : [],
    );
  }
}
