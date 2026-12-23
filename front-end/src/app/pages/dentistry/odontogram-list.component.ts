import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { faceCode, type MarkView } from './dentistry-rules';
import { formatDateTime } from '../medical-records/medical-records-rules';

/** Accessible twin of the drawing (RF-ODO-04): same marks as a real table, operable by keyboard. */
@Component({
  selector: 'app-odontogram-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, AppEmptyState, AppStatusBadge],
  styleUrl: './odontogram-list.component.scss',
  template: `
    <ng-container *transloco="let t">
      <form class="jump" (submit)="$event.preventDefault(); jump()">
        <label>
          <span>{{ t('dentistry.list.jumpLabel') }}</span>
          <select [value]="jumpTo()" (change)="jumpTo.set($any($event.target).value)">
            <option value="">{{ t('dentistry.sheet.choose') }}</option>
            @for (tooth of teeth(); track tooth) {
              <option [value]="tooth" [selected]="'' + tooth === jumpTo()">{{ tooth }}</option>
            }
          </select>
        </label>
        <button type="submit" class="open" [disabled]="!jumpTo()">
          {{ t('dentistry.list.open') }}
        </button>
      </form>
      @if (!rows().length) {
        <app-empty-state
          icon="file-text"
          [title]="t('dentistry.list.empty')"
          [description]="t('dentistry.list.emptyHint')"
        />
      } @else {
        <div
          class="scroll"
          role="region"
          [attr.aria-label]="t('dentistry.list.title')"
          tabindex="0"
        >
          <table>
            <caption class="sr-only">
              {{
                t('dentistry.list.caption')
              }}
            </caption>
            <thead>
              <tr>
                <th scope="col">{{ t('dentistry.list.tooth') }}</th>
                <th scope="col">{{ t('dentistry.list.faces') }}</th>
                <th scope="col">{{ t('dentistry.list.mark') }}</th>
                <th scope="col">{{ t('dentistry.list.status') }}</th>
                <th scope="col">{{ t('dentistry.list.date') }}</th>
                <th scope="col">
                  <span class="sr-only">{{ t('dentistry.list.actions') }}</span>
                </th>
              </tr>
            </thead>
            <tbody>
              @for (m of rows(); track m.key) {
                <tr>
                  <th scope="row">{{ m.tooth }}</th>
                  <td>{{ facesOf(m) }}</td>
                  <td>{{ m.name }}</td>
                  <td>
                    <app-status-badge [tone]="m.tone" [label]="t('dentistry.state.' + m.state)" />
                  </td>
                  <td>{{ m.recordedAt ? when(m.recordedAt) : '-' }}</td>
                  <td>
                    <button
                      type="button"
                      class="open"
                      [attr.aria-label]="t('dentistry.list.openTooth', { tooth: m.tooth })"
                      (click)="pick.emit(m.tooth)"
                    >
                      {{ t('dentistry.list.open') }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </ng-container>
  `,
})
export class OdontogramList {
  readonly marks = input.required<MarkView[]>();
  /** Teeth of the shown dentition, to open one that has no mark yet. */
  readonly teeth = input<number[]>([]);
  readonly zone = input<string | undefined>();
  readonly pick = output<number>();

  private readonly transloco = inject(TranslocoService);
  protected readonly jumpTo = signal('');
  protected readonly rows = computed(() =>
    [...this.marks()].sort((a, b) => a.tooth - b.tooth || a.key.localeCompare(b.key)),
  );

  protected facesOf(mark: MarkView): string {
    if (!mark.faces.length) return this.transloco.translate('dentistry.faces.whole');
    return mark.faces
      .map((f) => this.transloco.translate(`dentistry.faces.${faceCode(f, mark.tooth)}`))
      .join(', ');
  }

  protected jump(): void {
    if (this.jumpTo()) this.pick.emit(Number(this.jumpTo()));
  }

  protected when(iso: string): string {
    return formatDateTime(iso, this.zone());
  }
}
