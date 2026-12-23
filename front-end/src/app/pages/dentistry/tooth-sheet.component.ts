import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { formatDateTime } from '../medical-records/medical-records-rules';
import {
  canAdd,
  faceCode,
  pendingOf,
  toggleFace,
  type Choice,
  type MarkView,
  type PendingMark,
} from './dentistry-rules';

/** Sheet of one tooth: its marks, a form to add one (when editable) and its history. */
@Component({
  selector: 'app-tooth-sheet',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonButton, AppEmptyState, AppSkeletonList, AppStatusBadge],
  styleUrl: './tooth-sheet.component.scss',
  template: `
    <div class="sheet" *transloco="let t">
      <h2>{{ t('dentistry.sheet.title', { tooth: tooth() }) }}</h2>

      <section [attr.aria-label]="t('dentistry.sheet.marks')">
        <h3>{{ t('dentistry.sheet.marks') }}</h3>
        @if (!marks().length) {
          <p class="muted">{{ t('dentistry.sheet.noMarks') }}</p>
        } @else {
          <ul class="rows">
            @for (m of marks(); track m.key) {
              <li>
                <span class="grow">
                  <strong>{{ m.name }}</strong>
                  <span class="muted">{{ facesOf(m) }}</span>
                </span>
                <app-status-badge [tone]="m.tone" [label]="t('dentistry.state.' + m.state)" />
                @if (m.state === 'pending') {
                  <button type="button" class="link" (click)="remove.emit(pendingId(m))">
                    {{ t('dentistry.sheet.remove') }}
                  </button>
                }
              </li>
            }
          </ul>
        }
      </section>

      @if (!readOnly()) {
        <form
          class="add"
          [attr.aria-label]="t('dentistry.sheet.add')"
          (submit)="$event.preventDefault(); add()"
        >
          <h3>{{ t('dentistry.sheet.add') }}</h3>
          <label class="field">
            <span>{{ t('dentistry.sheet.choice') }}</span>
            <select [value]="choiceId()" (change)="choiceId.set($any($event.target).value)">
              <option value="">{{ t('dentistry.sheet.choose') }}</option>
              <optgroup [label]="t('dentistry.sheet.conditions')">
                @for (c of conditions(); track c.id) {
                  <option [value]="c.id" [selected]="c.id === choiceId()">{{ c.name }}</option>
                }
              </optgroup>
              @if (procedures().length) {
                <optgroup [label]="t('dentistry.sheet.procedures')">
                  @for (c of procedures(); track c.id) {
                    <option [value]="c.id" [selected]="c.id === choiceId()">{{ c.name }}</option>
                  }
                </optgroup>
              }
            </select>
          </label>
          @if (!choice()?.whole) {
            <fieldset>
              <legend>{{ t('dentistry.sheet.faces') }}</legend>
              <div class="faces">
                @for (f of faceList(); track f) {
                  <button
                    type="button"
                    class="face"
                    [attr.aria-pressed]="faces().includes(f)"
                    (click)="faces.set(toggle(faces(), f))"
                  >
                    <span aria-hidden="true">{{ code(f) }}</span>
                    <span class="sr-only">{{ t('dentistry.faces.' + code(f)) }}</span>
                  </button>
                }
              </div>
              <p class="muted">{{ t('dentistry.sheet.facesHint') }}</p>
            </fieldset>
          }
          <ion-button type="submit" [disabled]="!ready()">{{
            t('dentistry.sheet.addButton')
          }}</ion-button>
        </form>
      }

      <section [attr.aria-label]="t('dentistry.sheet.history')">
        <h3>{{ t('dentistry.sheet.history') }}</h3>
        @if (history() === null && !historyFailed()) {
          <app-skeleton-list [rows]="2" />
        } @else if (historyFailed()) {
          <p role="alert">{{ t('dentistry.sheet.historyFailed') }}</p>
        } @else if (!history()!.length) {
          <app-empty-state icon="clock" [title]="t('dentistry.sheet.noHistory')" />
        } @else {
          <ul class="rows">
            @for (h of history(); track h.key) {
              <li>
                <span class="grow">
                  <strong>{{ h.name }}</strong>
                  @if (h.voided) {
                    <span class="muted">({{ t('dentistry.sheet.voided') }})</span>
                  }
                  <span class="muted">{{ facesOf(h) }}</span>
                  <span class="muted">{{ h.author }} · {{ when(h.recordedAt) }}</span>
                </span>
              </li>
            }
          </ul>
        }
      </section>
    </div>
  `,
})
export class ToothSheet {
  readonly tooth = input.required<number>();
  readonly marks = input.required<MarkView[]>();
  readonly history = input<MarkView[] | null>(null);
  readonly historyFailed = input(false);
  readonly choices = input.required<Choice[]>();
  readonly faceList = input<string[]>(['M', 'D', 'O', 'V', 'L']);
  readonly readOnly = input(false);
  readonly zone = input<string | undefined>();
  readonly added = output<PendingMark>();
  readonly remove = output<number>();

  protected readonly choiceId = signal('');
  protected readonly faces = signal<string[]>([]);
  protected readonly toggle = toggleFace;
  protected readonly conditions = computed(() =>
    this.choices().filter((c) => c.kind === 'condition'),
  );
  protected readonly procedures = computed(() =>
    this.choices().filter((c) => c.kind === 'procedure'),
  );
  protected readonly choice = computed(() => this.choices().find((c) => c.id === this.choiceId()));
  protected readonly ready = computed(() => canAdd(this.choice(), this.faces()));

  protected code(face: string): string {
    return faceCode(face, this.tooth());
  }

  protected facesOf(mark: MarkView): string {
    return mark.faces.map((f) => faceCode(f, mark.tooth)).join(' ');
  }

  protected pendingId(mark: MarkView): number {
    return Number(mark.key.replace('pending-', ''));
  }

  protected when(iso: string | undefined): string {
    return iso ? formatDateTime(iso, this.zone()) : '';
  }

  protected add(): void {
    const choice = this.choice();
    if (!choice || !this.ready()) return;
    this.added.emit(pendingOf(this.tooth(), choice, this.faces()));
    this.choiceId.set('');
    this.faces.set([]);
  }
}
