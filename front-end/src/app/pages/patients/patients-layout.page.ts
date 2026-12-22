import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink, RouterOutlet } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { PatientSummary } from '../../api/generated/types.gen';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';
import {
  AppDataTable,
  type DataTableColumn,
  type DataTableState,
} from '../../ui/data-table/data-table.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { ageOn, displayName, formatBirthDate } from './patient-rules';
import { PatientsService } from './patients.service';

const DEBOUNCE_MS = 300;
const MIN_TERM = 3;

/** Search + list. At 1280 px the record opens beside the list; at 360 px it takes the whole screen. */
@Component({
  selector: 'app-patients-layout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    RouterOutlet,
    TranslocoDirective,
    HasPermissionDirective,
    IonContent,
    IonButton,
    AppIcon,
    AppDataTable,
    AppTextField,
  ],
  styles: `
    .layout {
      display: grid;
      gap: var(--app-space-4);
    }
    @media (min-width: 992px) {
      .layout {
        grid-template-columns: minmax(360px, 480px) minmax(0, 1fr);
        align-items: start;
      }
    }
    .layout--detail .list {
      display: none;
    }
    @media (min-width: 992px) {
      .layout--detail .list {
        display: block;
      }
    }
    .list {
      min-width: 0;
    }
    .list app-data-table {
      display: block;
      overflow-x: auto;
    }
    .head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
      margin-bottom: var(--app-space-4);
    }
    .head .app-page__title {
      margin: 0;
    }
    .search {
      display: block;
      margin-bottom: var(--app-space-3);
    }
    .section-title {
      margin: 0 0 var(--app-space-2);
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
      font-weight: 600;
    }
    .pane {
      min-width: 0;
    }
    .pane--empty {
      display: none;
      color: var(--app-color-text-muted);
    }
    @media (min-width: 992px) {
      .layout:not(.layout--detail) .pane--empty {
        display: block;
      }
    }
    .pager {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-2);
      margin-top: var(--app-space-3);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page">
          <div class="layout" [class.layout--detail]="hasChild()">
            <div class="list">
              <div class="head">
                <h1 class="app-page__title">{{ t('patients.title') }}</h1>
                <ion-button
                  *hasPermission="'patients.write'"
                  [routerLink]="['novo']"
                  queryParamsHandling="preserve"
                >
                  <app-icon slot="start" name="plus" />
                  {{ t('patients.new') }}
                </ion-button>
              </div>

              <app-text-field
                class="search"
                [label]="t('patients.search.label')"
                [hint]="t('patients.search.hint')"
              >
                <input
                  type="search"
                  autocomplete="off"
                  [value]="term()"
                  (input)="onInput($any($event.target).value)"
                />
              </app-text-field>

              @if (searching()) {
                <h2 class="section-title">{{ t('patients.search.results') }}</h2>
              } @else if (rows().length) {
                <h2 class="section-title">{{ t('patients.search.recent') }}</h2>
              }

              <app-data-table
                [columns]="columns()"
                [rows]="rows()"
                [rowKey]="rowKey"
                [state]="tableState()"
                [caption]="t('patients.title')"
                [emptyTitle]="t(searching() ? 'patients.search.none' : 'patients.search.start')"
                [emptyDescription]="
                  t(searching() ? 'patients.search.noneHint' : 'patients.search.startHint')
                "
                [skeletonRows]="5"
                (rowActivate)="open($event)"
                (retry)="reload()"
              />

              @if (searching() && pages() > 1) {
                <nav class="pager" [attr.aria-label]="t('patients.search.pages')">
                  <ion-button
                    fill="outline"
                    size="small"
                    [disabled]="page() <= 1"
                    (click)="go(page() - 1)"
                  >
                    {{ t('patients.search.previous') }}
                  </ion-button>
                  <span>{{ t('patients.search.page', { page: page(), pages: pages() }) }}</span>
                  <ion-button
                    fill="outline"
                    size="small"
                    [disabled]="page() >= pages()"
                    (click)="go(page() + 1)"
                  >
                    {{ t('patients.search.next') }}
                  </ion-button>
                </nav>
              }
            </div>

            <div class="pane">
              <router-outlet (activate)="hasChild.set(true)" (deactivate)="hasChild.set(false)" />
              @if (!hasChild()) {
                <p class="pane--empty">{{ t('patients.pickOne') }}</p>
              }
            </div>
          </div>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class PatientsLayoutPage {
  private readonly patients = inject(PatientsService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly transloco = inject(TranslocoService);
  private readonly destroyRef = inject(DestroyRef);
  private timer: ReturnType<typeof setTimeout> | undefined;
  private sequence = 0;

  readonly hasChild = signal(false);
  /** Term shown in the input (may be ahead of the URL while debouncing). */
  readonly term = signal('');
  readonly page = signal(1);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly failed = signal(false);
  private readonly found = signal<PatientSummary[]>([]);

  private readonly query = toSignal(this.route.queryParamMap, { requireSync: false });
  /** Term that is actually sent: 3+ characters, otherwise the list shows recent patients. */
  readonly activeTerm = computed(() => {
    const q = (this.query()?.get('q') ?? '').trim();
    return q.length >= MIN_TERM ? q : '';
  });
  readonly searching = computed(() => this.activeTerm() !== '');
  readonly pages = computed(() => Math.max(Math.ceil(this.total() / 20), 1));
  readonly rows = computed(() => (this.searching() ? this.found() : this.patients.recent()));

  readonly rowKey = (p: PatientSummary) => p.id;
  readonly tableState = computed<DataTableState>(() =>
    this.searching() && this.loading()
      ? 'loading'
      : this.failed()
        ? 'error'
        : this.rows().length === 0
          ? 'empty'
          : 'ready',
  );
  readonly columns = computed<DataTableColumn<PatientSummary>[]>(() => {
    const t = (key: string, params?: Record<string, unknown>) =>
      this.transloco.translate(key, params);
    return [
      { key: 'name', header: t('patients.columns.name'), primary: true, render: displayName },
      {
        key: 'civil',
        header: t('patients.columns.civilName'),
        render: (p) => (p.socialName?.trim() ? p.fullName : ''),
        meta: true,
      },
      {
        key: 'age',
        header: t('patients.columns.age'),
        kind: 'tabular',
        render: (p) => t('patients.years', { age: ageOn(p.birthDate) ?? '' }),
        meta: true,
      },
      {
        key: 'birthDate',
        header: t('patients.columns.birthDate'),
        kind: 'tabular',
        render: (p) => formatBirthDate(p.birthDate),
        meta: true,
      },
    ];
  });

  constructor() {
    this.destroyRef.onDestroy(() => clearTimeout(this.timer));
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.term.set(params.get('q') ?? '');
      this.page.set(Math.max(Number(params.get('page')) || 1, 1));
    });
    effect(() => {
      const term = this.activeTerm();
      const page = this.page();
      this.patients.version();
      untracked(() => void this.run(term, page));
    });
  }

  onInput(value: string): void {
    this.term.set(value);
    clearTimeout(this.timer);
    this.timer = setTimeout(() => {
      void this.router.navigate([], {
        relativeTo: this.route,
        queryParams: { q: value.trim() || null, page: null },
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    }, DEBOUNCE_MS);
  }

  go(page: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }

  open(patient: PatientSummary): void {
    void this.router.navigate(['/app/pacientes', patient.id], { queryParamsHandling: 'preserve' });
  }

  reload(): void {
    void this.run(this.activeTerm(), this.page());
  }

  private async run(term: string, page: number): Promise<void> {
    if (!term) {
      this.failed.set(false);
      this.loading.set(false);
      return;
    }
    const mine = ++this.sequence;
    this.loading.set(true);
    const result = await this.patients.search(term, page);
    if (mine !== this.sequence) return;
    this.loading.set(false);
    this.failed.set(!result.ok);
    this.found.set(result.ok ? result.data.items : []);
    this.total.set(result.ok ? Number(result.data.total) : 0);
  }
}
