import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { AppEmptyState } from '../empty-state/empty-state.component';
import { AppErrorState } from '../error-state/error-state.component';
import { AppSkeletonList } from '../skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../status-badge/status-badge.component';
import { StatusTone } from '../status-tone';

export type DataTableState = 'loading' | 'empty' | 'error' | 'ready';
export type RowKey = string | number;

export interface DataTableColumn<T> {
  /** Property read from the row when no `render` is given. */
  key: string;
  /** Column header, already translated. */
  header: string;
  /** Primary column: leads the stacked list and holds the row target. */
  primary?: boolean;
  /** `money` aligns right with tabular numerals; `tabular` only uses tabular numerals. */
  kind?: 'text' | 'money' | 'tabular';
  render?: (row: T) => string;
  /** In the stacked list, shown as a muted line under the primary text (joined with \" · \"). */
  meta?: boolean;
  /** In the stacked list, prefixes the meta value with the column header ("Atual: 29"). */
  metaLabeled?: boolean;
  /** Renders the cell as a status badge. */
  badge?: (row: T) => { tone: StatusTone; label: string };
}

const MD_QUERY = '(min-width: 768px)';

/** Dense table with loading/empty/error/ready states, full-row target and a stacked list below md. */
@Component({
  selector: 'app-data-table',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NgTemplateOutlet, AppSkeletonList, AppEmptyState, AppErrorState, AppStatusBadge],
  styleUrl: './data-table.component.scss',
  template: `
    @switch (state()) {
      @case ('loading') {
        <app-skeleton-list [rows]="skeletonRows()" />
      }
      @case ('empty') {
        <app-empty-state
          [title]="emptyTitle()"
          [description]="emptyDescription()"
          [actionLabel]="emptyActionLabel()"
          (action)="emptyAction.emit()"
        />
      }
      @case ('error') {
        <app-error-state (retry)="retry.emit()" />
      }
      @default {
        @if (wide()) {
          <table class="table">
            <caption class="sr-only">
              {{
                caption()
              }}
            </caption>
            <thead>
              <tr>
                @if (selectable()) {
                  <th class="cell--check">
                    <span class="sr-only">{{ selectLabel() }}</span>
                  </th>
                }
                @for (col of columns(); track col.key) {
                  <th scope="col" [class]="cellClass(col)">{{ col.header }}</th>
                }
              </tr>
            </thead>
            <tbody>
              @for (row of rows(); track rowKey()(row)) {
                <tr
                  class="row"
                  [class.row--selected]="isSelected(row)"
                  [class.row--static]="!interactive()"
                  (click)="interactive() && rowActivate.emit(row)"
                >
                  @if (selectable()) {
                    <td class="cell--check" (click)="$event.stopPropagation()">
                      <input
                        type="checkbox"
                        [checked]="isSelected(row)"
                        [attr.aria-label]="selectLabel()"
                        (change)="toggle(row)"
                      />
                    </td>
                  }
                  @for (col of columns(); track col.key) {
                    <td [class]="cellClass(col)">
                      @if (col.primary && interactive()) {
                        <button type="button" class="row-target">{{ text(row, col) }}</button>
                      } @else if (col.primary) {
                        <span class="row-text">{{ text(row, col) }}</span>
                      } @else if (col.badge; as badge) {
                        <app-status-badge [tone]="badge(row).tone" [label]="badge(row).label" />
                      } @else {
                        {{ text(row, col) }}
                      }
                    </td>
                  }
                </tr>
              }
            </tbody>
          </table>
        } @else {
          <ul class="stack">
            @for (row of rows(); track rowKey()(row)) {
              <li>
                @if (interactive()) {
                  <button type="button" class="stack__item" (click)="rowActivate.emit(row)">
                    <ng-container *ngTemplateOutlet="stackBody; context: { $implicit: row }" />
                  </button>
                } @else {
                  <div class="stack__item stack__item--static">
                    <ng-container *ngTemplateOutlet="stackBody; context: { $implicit: row }" />
                  </div>
                }
              </li>
            }
          </ul>
        }
      }
    }
    <ng-template #stackBody let-row>
      <span class="stack__text">
        <span class="stack__main">{{ primaryText(row) }}</span>
        @if (metaText(row); as meta) {
          <span class="stack__meta">{{ meta }}</span>
        }
      </span>
      @if (statusColumn(); as col) {
        <app-status-badge [tone]="col.badge!(row).tone" [label]="col.badge!(row).label" />
      }
    </ng-template>
  `,
})
export class AppDataTable<T> {
  readonly columns = input.required<DataTableColumn<T>[]>();
  readonly rows = input.required<T[]>();
  readonly rowKey = input.required<(row: T) => RowKey>();
  readonly state = input<DataTableState>('ready');
  /** False for read-only rows (no row target, no hover, no click). */
  readonly interactive = input(true);
  readonly selectable = input(false);
  readonly selected = model<RowKey[]>([]);
  /** Accessible table name (visually hidden). */
  readonly caption = input('');
  readonly selectLabel = input('');
  readonly skeletonRows = input(5);
  readonly emptyTitle = input('');
  readonly emptyDescription = input('');
  readonly emptyActionLabel = input('');

  readonly rowActivate = output<T>();
  readonly retry = output<void>();
  readonly emptyAction = output<void>();

  private readonly mq = typeof matchMedia === 'function' ? matchMedia(MD_QUERY) : null;
  protected readonly wide = signal(this.mq?.matches ?? true);
  protected readonly statusColumn = computed(() => this.columns().find((c) => c.badge));

  constructor() {
    this.mq?.addEventListener?.('change', (e) => this.wide.set(e.matches));
  }

  protected cellClass(col: DataTableColumn<T>): string {
    return col.kind === 'money' ? 'cell--money' : col.kind === 'tabular' ? 'cell--tabular' : '';
  }

  protected text(row: T, col: DataTableColumn<T>): string {
    if (col.render) return col.render(row);
    const value = (row as Record<string, unknown>)[col.key];
    return value == null ? '' : String(value);
  }

  protected primaryText(row: T): string {
    const col = this.columns().find((c) => c.primary) ?? this.columns()[0];
    return this.text(row, col);
  }

  protected metaText(row: T): string {
    return this.columns()
      .filter((c) => c.meta)
      .map((c) => ({ c, value: this.text(row, c) }))
      .filter(({ value }) => Boolean(value))
      .map(({ c, value }) => (c.metaLabeled ? `${c.header}: ${value}` : value))
      .join(' · ');
  }

  protected isSelected(row: T): boolean {
    return this.selected().includes(this.rowKey()(row));
  }

  protected toggle(row: T): void {
    const key = this.rowKey()(row);
    this.selected.update((list) =>
      list.includes(key) ? list.filter((k) => k !== key) : [...list, key],
    );
  }
}
