import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import type { ViewWillEnter } from '@ionic/angular';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { PlatformAuditItem, PlatformOrganizationItem } from '../../api/generated/types.gen';
import { Viewport } from '../../core/navigation/viewport';
import { SessionStore } from '../../core/session/session.store';
import {
  AppDataTable,
  type DataTableColumn,
  type DataTableState,
} from '../../ui/data-table/data-table.component';
import { AppDateTimePicker } from '../../ui/date-time-picker/date-time-picker.component';
import { pickerLabels } from '../../ui/date-time-picker/picker-labels';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { formatDateTime } from '../medical-records/medical-records-rules';
import { InViewDirective } from './in-view.directive';
import {
  auditActionKey,
  auditRange,
  pickAuditItem,
  sanitizeFreeText,
  shortId,
} from './platform-rules';
import { PLATFORM_PAGE_SIZE, PlatformService } from './platform.service';

const ORG_OPTIONS_PAGE_SIZE = 100;
/** Option value of "everything": an empty value would leave the floating label on top of the text. */
const ALL = 'all';

/** W-AUD-03 / D-SUP-04: platform audit. Newest first, filtered by organization, kind and period. */
@Component({
  selector: 'app-platform-audit-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonButton,
    AppDataTable,
    AppDateTimePicker,
    AppTextField,
    InViewDirective,
  ],
  styleUrl: './platform-pages.scss',
  styles: `
    .filters {
      display: grid;
      gap: var(--app-space-3);
      margin-bottom: var(--app-space-4);
    }
    .periods {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: var(--app-space-3);
    }
    @media (width >= 768px) {
      .filters {
        grid-template-columns: repeat(3, minmax(0, 1fr));
        align-items: start;
      }
      .periods {
        grid-column: span 2;
      }
    }
    .period {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-1);
    }
    .period__label {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
    }
    .clear {
      justify-self: start;
    }
    .more {
      display: flex;
      justify-content: center;
      padding: var(--app-space-4) 0;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page">
          <h1 class="app-page__title">{{ t('platformAudit.title') }}</h1>
          <p class="app-page__lead">{{ t('platformAudit.lead') }}</p>

          <form
            class="filters"
            role="search"
            [attr.aria-label]="t('platformAudit.filters.label')"
            (submit)="$event.preventDefault()"
          >
            <app-text-field [label]="t('platformAudit.filters.organization')">
              <select (change)="onOrganization($any($event.target).value)">
                <option [value]="ALL" [selected]="orgFilter() === ''">
                  {{ t('platformAudit.filters.allOrganizations') }}
                </option>
                @for (option of organizationOptions(); track option.id) {
                  <option [value]="option.id" [selected]="option.id === orgFilter()">
                    {{ option.name }}
                  </option>
                }
              </select>
            </app-text-field>
            <app-text-field [label]="t('platformAudit.filters.actor')">
              <select (change)="onActor($any($event.target).value)">
                <option [value]="ALL" [selected]="actorFilter() === ''">
                  {{ t('platformAudit.filters.allActors') }}
                </option>
                @for (option of actorOptions(); track option.id) {
                  <option [value]="option.id" [selected]="option.id === actorFilter()">
                    {{ option.label }}
                  </option>
                }
              </select>
            </app-text-field>
            <app-text-field [label]="t('platformAudit.filters.kind')">
              <select (change)="onKind($any($event.target).value)">
                @for (option of kindOptions(); track option.value) {
                  <option [value]="option.value" [selected]="option.value === (kind() || ALL)">
                    {{ option.label }}
                  </option>
                }
              </select>
            </app-text-field>
            <div class="periods">
              <div class="period">
                <span class="period__label">{{ t('platformAudit.filters.from') }}</span>
                <app-date-time-picker
                  dateOnly
                  [labels]="labels(t)"
                  [ariaLabel]="t('platformAudit.filters.from')"
                  [placeholder]="t('platformAudit.filters.pickerPlaceholder')"
                  [doneLabel]="t('common.done')"
                  [max]="to()"
                  [date]="from()"
                  (dateChange)="onFrom($event)"
                />
              </div>
              <div class="period">
                <span class="period__label">{{ t('platformAudit.filters.to') }}</span>
                <app-date-time-picker
                  dateOnly
                  [labels]="labels(t)"
                  [ariaLabel]="t('platformAudit.filters.to')"
                  [placeholder]="t('platformAudit.filters.pickerPlaceholder')"
                  [doneLabel]="t('common.done')"
                  [min]="from()"
                  [date]="to()"
                  (dateChange)="onTo($event)"
                />
              </div>
            </div>
            @if (filtered()) {
              <ion-button class="clear" fill="clear" size="small" (click)="clear()">{{
                t('platformAudit.filters.clear')
              }}</ion-button>
            }
          </form>

          <app-data-table
            [columns]="columns()"
            [rows]="rows()"
            [rowKey]="rowKey"
            [state]="tableState()"
            [interactive]="false"
            [caption]="t('platformAudit.title')"
            [emptyTitle]="t('platformAudit.empty')"
            [emptyDescription]="t('platformAudit.emptyHint')"
            [skeletonRows]="6"
            (retry)="reload()"
          />

          @if (tableState() === 'ready' || loadingMore()) {
            @if (viewport.desktop()) {
              @if (pages() > 1) {
                <nav class="pager" [attr.aria-label]="t('platformAudit.pagination')">
                  <ion-button fill="outline" [disabled]="page() <= 1" (click)="goTo(page() - 1)">{{
                    t('platformAudit.previous')
                  }}</ion-button>
                  <span>{{ t('platformAudit.page', { page: page(), pages: pages() }) }}</span>
                  <ion-button
                    fill="outline"
                    [disabled]="page() >= pages()"
                    (click)="goTo(page() + 1)"
                    >{{ t('platformAudit.next') }}</ion-button
                  >
                </nav>
              }
            } @else if (hasMore()) {
              <div class="more" appInView (inView)="loadMore()">
                <ion-button fill="outline" [disabled]="loadingMore()" (click)="loadMore()">{{
                  loadingMore() ? t('common.loading') : t('platformAudit.loadMore')
                }}</ion-button>
              </div>
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class PlatformAuditPage implements ViewWillEnter {
  /** Query param `organizationId`: the detail page opens the audit already filtered. */
  protected readonly ALL = ALL;

  readonly organizationId = input<string | undefined>();

  private readonly platform = inject(PlatformService);
  private readonly router = inject(Router);
  private readonly session = inject(SessionStore);
  private readonly transloco = inject(TranslocoService);
  protected readonly viewport = inject(Viewport);

  readonly orgFilter = signal('');
  readonly kind = signal('');
  readonly actorFilter = signal('');
  /** Platform admins seen in the trail; the API has no list of admins (gap noted in the change). */
  readonly seenActors = signal<string[]>([]);
  readonly from = signal<string | null>(null);
  readonly to = signal<string | null>(null);
  readonly page = signal(1);
  readonly rows = signal<PlatformAuditItem[]>([]);
  readonly total = signal(0);
  readonly loading = signal(true);
  readonly loadingMore = signal(false);
  readonly failed = signal(false);
  /** Organizations known by name (filter options and the organization column). */
  readonly organizations = signal<PlatformOrganizationItem[]>([]);

  private ticket = 0;

  readonly rowKey = (item: PlatformAuditItem) => item.id;
  readonly pages = computed(() => Math.max(1, Math.ceil(this.total() / PLATFORM_PAGE_SIZE)));
  readonly hasMore = computed(() => this.rows().length < this.total());
  readonly filtered = computed(
    () => !!(this.orgFilter() || this.actorFilter() || this.kind() || this.from() || this.to()),
  );
  readonly tableState = computed<DataTableState>(() =>
    this.loading()
      ? 'loading'
      : this.failed()
        ? 'error'
        : this.rows().length === 0
          ? 'empty'
          : 'ready',
  );
  readonly organizationOptions = computed(() =>
    [...this.organizations()].sort((a, b) => a.name.localeCompare(b.name, 'pt-BR')),
  );
  readonly actorOptions = computed(() => {
    const me = this.session.userId();
    const others = this.seenActors().filter((id) => id !== me);
    return [
      ...(me ? [{ id: me, label: this.transloco.translate('platformAudit.filters.me') }] : []),
      ...others.map((id) => ({
        id,
        label: this.transloco.translate('platformAudit.actor', { id: shortId(id) }),
      })),
    ];
  });
  readonly kindOptions = computed(() =>
    [ALL, 'platform', 'denied'].map((value) => ({
      value,
      label: this.transloco.translate(`platformAudit.kinds.${value}`),
    })),
  );

  readonly columns = computed<DataTableColumn<PlatformAuditItem>[]>(() => {
    const t = (key: string, params?: Record<string, unknown>) =>
      this.transloco.translate(key, params);
    const you = t('platform.you');
    return [
      {
        key: 'occurredAt',
        header: t('platformAudit.columns.when'),
        meta: true,
        kind: 'tabular',
        render: (item) => formatDateTime(item.occurredAt),
      },
      {
        key: 'action',
        header: t('platformAudit.columns.action'),
        primary: true,
        render: (item) => t(auditActionKey(item.kind, item.action)),
      },
      {
        key: 'organizationId',
        header: t('platformAudit.columns.organization'),
        meta: true,
        render: (item) => this.organizationName(item.organizationId),
      },
      {
        key: 'result',
        header: t('platformAudit.columns.result'),
        badge: (item) => ({
          tone: item.result === 'success' ? 'success' : 'critical',
          label: this.resultLabel(item.result),
        }),
      },
      {
        key: 'actorUserId',
        header: t('platformAudit.columns.actor'),
        meta: true,
        render: (item) =>
          !item.actorUserId
            ? ''
            : item.actorUserId === this.session.userId()
              ? you
              : t('platformAudit.actor', { id: shortId(item.actorUserId) }),
      },
      {
        key: 'reason',
        header: t('platformAudit.columns.reason'),
        meta: true,
        render: (item) => sanitizeFreeText(item.reason),
      },
    ];
  });

  ionViewWillEnter(): void {
    this.orgFilter.set(this.organizationId() ?? '');
    void this.start();
  }

  labels(t: (key: string) => string) {
    return pickerLabels(t);
  }

  onOrganization(value: string): void {
    this.orgFilter.set(value === ALL ? '' : value);
    void this.reload();
  }

  onActor(value: string): void {
    this.actorFilter.set(value === ALL ? '' : value);
    void this.reload();
  }

  onKind(value: string): void {
    this.kind.set(value === ALL ? '' : value);
    void this.reload();
  }

  onFrom(value: string | null): void {
    this.from.set(value);
    void this.reload();
  }

  onTo(value: string | null): void {
    this.to.set(value);
    void this.reload();
  }

  clear(): void {
    this.orgFilter.set('');
    this.actorFilter.set('');
    this.kind.set('');
    this.from.set(null);
    this.to.set(null);
    void this.reload();
  }

  reload(): Promise<void> {
    return this.fetch(1, false);
  }

  loadMore(): Promise<void> {
    if (this.loading() || this.loadingMore() || !this.hasMore()) return Promise.resolve();
    return this.fetch(this.page() + 1, true);
  }

  goTo(page: number): Promise<void> {
    return this.fetch(Math.min(Math.max(1, page), this.pages()), false);
  }

  /** Names first (filter options and column), then the events. */
  async start(): Promise<void> {
    await this.loadOrganizations();
    await this.reload();
  }

  private organizationName(id: string | null): string {
    if (!id) return '';
    const known = this.organizations().find((org) => org.id === id);
    return (
      known?.name ??
      this.transloco.translate('platformAudit.filters.unknownOrganization', { id: shortId(id) })
    );
  }

  private resultLabel(result: string): string {
    const key = `platformAudit.results.${result}`;
    return ['success', 'denied', 'error'].includes(result) ? this.transloco.translate(key) : result;
  }

  private async loadOrganizations(): Promise<void> {
    const result = await this.platform.listOrganizations({
      page: 1,
      pageSize: ORG_OPTIONS_PAGE_SIZE,
    });
    if (!result.ok) {
      if (result.status === 403) void this.router.navigate(['/app/sem-permissao']);
      return;
    }
    const known = [...result.data.items];
    const wanted = this.orgFilter();
    if (wanted && !known.some((org) => org.id === wanted)) {
      const one = await this.platform.getOrganization(wanted);
      if (one.ok) known.push(one.data);
    }
    this.organizations.set(known);
  }

  private async fetch(page: number, append: boolean): Promise<void> {
    const ticket = ++this.ticket;
    if (append) this.loadingMore.set(true);
    else this.loading.set(true);
    const range = auditRange(this.from(), this.to());
    const result = await this.platform.audit({
      organizationId: this.orgFilter(),
      actorUserId: this.actorFilter(),
      kind: this.kind(),
      from: range.from,
      to: range.to,
      page,
    });
    if (ticket !== this.ticket) return;
    this.loading.set(false);
    this.loadingMore.set(false);
    if (!result.ok) {
      if (result.status === 403) void this.router.navigate(['/app/sem-permissao']);
      this.failed.set(true);
      if (!append) this.rows.set([]);
      return;
    }
    this.failed.set(false);
    this.page.set(result.data.page);
    this.total.set(result.data.total);
    const items = result.data.items.map(pickAuditItem);
    this.rows.update((current) => (append ? [...current, ...items] : items));
    const actors = items.map((item) => item.actorUserId).filter((id): id is string => !!id);
    this.seenActors.update((known) => [...new Set([...known, ...actors])]);
  }
}
