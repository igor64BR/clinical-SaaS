import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { ViewWillEnter } from '@ionic/angular';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { PlatformOrganizationItem } from '../../api/generated/types.gen';
import { Viewport } from '../../core/navigation/viewport';
import {
  AppDataTable,
  type DataTableColumn,
  type DataTableState,
} from '../../ui/data-table/data-table.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppSegmented } from '../../ui/segmented/segmented.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { InViewDirective } from './in-view.directive';
import { formatCnpj } from './platform-rules';
import { PLATFORM_PAGE_SIZE, PlatformService } from './platform.service';

export const SEARCH_DEBOUNCE_MS = 300;

/** W-SUP-01 / D-SUP-01: organizations of the platform. Stacked list with infinite scroll at 360, table with pages at 1280. */
@Component({
  selector: 'app-organizations-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppIcon,
    AppDataTable,
    AppSegmented,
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
    @media (width >= 768px) {
      .filters {
        grid-template-columns: minmax(0, 1fr) auto;
        align-items: start;
      }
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
          <div class="app-page__head">
            <h1 class="app-page__title">{{ t('platform.organizations.title') }}</h1>
            <ion-button routerLink="/app/organizacoes/nova">
              <app-icon slot="start" name="plus" />
              {{ t('platform.organizations.new') }}
            </ion-button>
          </div>

          <div class="filters">
            <app-text-field
              [label]="t('platform.organizations.search')"
              [hint]="t('platform.organizations.searchHint')"
            >
              <input
                type="search"
                autocomplete="off"
                [value]="search()"
                (input)="onSearch($any($event.target).value)"
              />
            </app-text-field>
            <app-segmented
              [options]="statusOptions()"
              [value]="status()"
              [ariaLabel]="t('platform.organizations.filter')"
              (valueChange)="onStatus($event)"
            />
          </div>

          <app-data-table
            [columns]="columns()"
            [rows]="rows()"
            [rowKey]="rowKey"
            [state]="tableState()"
            [caption]="t('platform.organizations.title')"
            [emptyTitle]="t(emptyTitleKey())"
            [emptyDescription]="t('platform.organizations.emptyHint')"
            [skeletonRows]="5"
            (rowActivate)="open($event)"
            (retry)="reload()"
          />

          @if (tableState() === 'ready' || loadingMore()) {
            @if (viewport.desktop()) {
              @if (pages() > 1) {
                <nav class="pager" [attr.aria-label]="t('platform.organizations.pagination')">
                  <ion-button fill="outline" [disabled]="page() <= 1" (click)="goTo(page() - 1)">
                    {{ t('platform.organizations.previous') }}
                  </ion-button>
                  <span>{{
                    t('platform.organizations.page', { page: page(), pages: pages() })
                  }}</span>
                  <ion-button
                    fill="outline"
                    [disabled]="page() >= pages()"
                    (click)="goTo(page() + 1)"
                  >
                    {{ t('platform.organizations.next') }}
                  </ion-button>
                </nav>
              }
            } @else if (hasMore()) {
              <div class="more" appInView (inView)="loadMore()">
                <ion-button fill="outline" [disabled]="loadingMore()" (click)="loadMore()">
                  {{
                    loadingMore()
                      ? t('platform.organizations.loadingMore')
                      : t('platform.organizations.loadMore')
                  }}
                </ion-button>
              </div>
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class OrganizationsPage implements ViewWillEnter {
  private readonly router = inject(Router);
  private readonly platform = inject(PlatformService);
  private readonly transloco = inject(TranslocoService);
  protected readonly viewport = inject(Viewport);

  readonly search = signal('');
  readonly status = signal('');
  readonly page = signal(1);
  readonly rows = signal<PlatformOrganizationItem[]>([]);
  readonly total = signal(0);
  readonly loading = signal(true);
  readonly loadingMore = signal(false);
  readonly failed = signal(false);

  private debounce: ReturnType<typeof setTimeout> | undefined;
  /** Ignores answers of requests that a newer filter already replaced. */
  private ticket = 0;

  readonly rowKey = (org: PlatformOrganizationItem) => org.id;
  readonly pages = computed(() => Math.max(1, Math.ceil(this.total() / PLATFORM_PAGE_SIZE)));
  readonly hasMore = computed(() => this.rows().length < this.total());
  readonly filtered = computed(() => this.search().trim() !== '' || this.status() !== '');
  readonly emptyTitleKey = computed(() =>
    this.filtered() ? 'platform.organizations.empty' : 'platform.organizations.emptyFirst',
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

  readonly statusOptions = computed(() => {
    const t = (key: string) => this.transloco.translate(key);
    return [
      { value: '', label: t('platform.organizations.filters.all') },
      { value: 'active', label: t('platform.organizations.filters.active') },
      { value: 'suspended', label: t('platform.organizations.filters.suspended') },
    ];
  });

  readonly columns = computed<DataTableColumn<PlatformOrganizationItem>[]>(() => {
    const t = (key: string, params?: Record<string, unknown>) =>
      this.transloco.translate(key, params);
    return [
      { key: 'name', header: t('platform.organizations.columns.name'), primary: true },
      {
        key: 'cnpj',
        header: t('platform.organizations.columns.cnpj'),
        meta: true,
        kind: 'tabular',
        render: (org) => formatCnpj(org.cnpj ?? ''),
      },
      {
        key: 'unitCount',
        header: t('platform.organizations.columns.units'),
        meta: true,
        kind: 'tabular',
        render: (org) => t('platform.organizations.unitsCount', { count: Number(org.unitCount) }),
      },
      {
        key: 'userCount',
        header: t('platform.organizations.columns.users'),
        meta: true,
        kind: 'tabular',
        render: (org) =>
          Number(org.userCount) === 1
            ? t('platform.organizations.usersCountOne')
            : t('platform.organizations.usersCount', { count: Number(org.userCount) }),
      },
      {
        key: 'status',
        header: t('platform.organizations.columns.status'),
        badge: (org) =>
          org.status === 'suspended'
            ? { tone: 'warning', label: t('platform.status.suspended') }
            : { tone: 'success', label: t('platform.status.active') },
      },
    ];
  });

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.debounce));
  }

  ionViewWillEnter(): void {
    void this.reload();
  }

  onSearch(value: string): void {
    this.search.set(value);
    clearTimeout(this.debounce);
    this.debounce = setTimeout(() => void this.reload(), SEARCH_DEBOUNCE_MS);
  }

  onStatus(value: string): void {
    this.status.set(value);
    clearTimeout(this.debounce);
    void this.reload();
  }

  open(org: PlatformOrganizationItem): void {
    void this.router.navigate(['/app/organizacoes', org.id]);
  }

  /** First page of the current filter. */
  reload(): Promise<void> {
    return this.fetch(1, false);
  }

  /** 360: appends the next page. */
  loadMore(): Promise<void> {
    if (this.loading() || this.loadingMore() || !this.hasMore()) return Promise.resolve();
    return this.fetch(this.page() + 1, true);
  }

  /** 1280: replaces the page. */
  goTo(page: number): Promise<void> {
    return this.fetch(Math.min(Math.max(1, page), this.pages()), false);
  }

  private async fetch(page: number, append: boolean): Promise<void> {
    const ticket = ++this.ticket;
    if (append) this.loadingMore.set(true);
    else this.loading.set(true);
    const result = await this.platform.listOrganizations({
      search: this.search(),
      status: this.status(),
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
    this.rows.update((current) =>
      append ? [...current, ...result.data.items] : result.data.items,
    );
  }
}
