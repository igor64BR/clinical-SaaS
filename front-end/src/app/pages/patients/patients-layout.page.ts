import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink, RouterOutlet } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PatientSummary } from '../../api/generated/types.gen';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { PatientListItem } from './patient-list-item.component';
import { PatientsService, prefetchIndex } from './patients.service';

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
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
    PatientListItem,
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
    .cards {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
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
    .more {
      display: flex;
      justify-content: center;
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

              @switch (tableState()) {
                @case ('loading') {
                  <app-skeleton-list [rows]="5" />
                }
                @case ('error') {
                  <app-error-state (retry)="reload()" />
                }
                @case ('empty') {
                  <app-empty-state
                    icon="search"
                    [title]="t(searching() ? 'patients.search.none' : 'patients.search.start')"
                    [description]="
                      t(searching() ? 'patients.search.noneHint' : 'patients.search.startHint')
                    "
                  />
                }
                @default {
                  <ul class="cards" [attr.aria-label]="t('patients.title')">
                    @for (p of rows(); track p.id; let i = $index) {
                      <li>
                        <app-patient-list-item [patient]="p" (activate)="open($event)" />
                        @if (i === prefetchAt() && nextCursor()) {
                          <span class="prefetch" #sentinel aria-hidden="true"></span>
                        }
                      </li>
                    }
                  </ul>
                }
              }

              @if (nextCursor() && tableState() === 'ready') {
                <div class="more">
                  <ion-button
                    fill="outline"
                    size="small"
                    [disabled]="loadingMore()"
                    (click)="loadMore()"
                  >
                    {{ t(loadingMore() ? 'patients.search.loadingMore' : 'patients.search.more') }}
                  </ion-button>
                </div>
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
  private readonly destroyRef = inject(DestroyRef);
  private timer: ReturnType<typeof setTimeout> | undefined;
  private sequence = 0;

  readonly hasChild = signal(false);
  /** Term shown in the input (may be ahead of the URL while debouncing). */
  readonly term = signal('');
  readonly nextCursor = signal<string | null>(null);
  readonly loading = signal(false);
  readonly loadingMore = signal(false);
  /** Start index of the last loaded page; drives the early prefetch sentinel. */
  private readonly lastPageStart = signal(0);
  readonly prefetchAt = computed(() => prefetchIndex(this.rows().length, this.lastPageStart()));
  readonly failed = signal(false);
  private readonly found = signal<PatientSummary[]>([]);

  private readonly query = toSignal(this.route.queryParamMap, { requireSync: false });
  /** Term that is actually sent: 3+ characters, otherwise the API returns the most recent patients. */
  readonly activeTerm = computed(() => {
    const q = (this.query()?.get('q') ?? '').trim();
    return q.length >= MIN_TERM ? q : '';
  });
  readonly searching = computed(() => this.activeTerm() !== '');
  readonly rows = this.found.asReadonly();
  private readonly sentinel = viewChild<ElementRef<HTMLElement>>('sentinel');

  readonly tableState = computed<'loading' | 'error' | 'empty' | 'ready'>(() =>
    this.loading()
      ? 'loading'
      : this.failed()
        ? 'error'
        : this.rows().length === 0
          ? 'empty'
          : 'ready',
  );
  constructor() {
    this.destroyRef.onDestroy(() => clearTimeout(this.timer));
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.term.set(params.get('q') ?? '');
    });
    effect(() => {
      const term = this.activeTerm();
      this.patients.version();
      untracked(() => void this.run(term));
    });
    // Lazy load: when the 5th item of the last page scrolls into view, prefetch the next page.
    effect((onCleanup) => {
      const el = this.sentinel()?.nativeElement;
      if (!el || typeof IntersectionObserver === 'undefined') return;
      const observer = new IntersectionObserver((entries) => {
        if (entries.some((e) => e.isIntersecting)) void this.loadMore();
      });
      observer.observe(el);
      onCleanup(() => observer.disconnect());
    });
  }

  onInput(value: string): void {
    this.term.set(value);
    clearTimeout(this.timer);
    this.timer = setTimeout(() => {
      void this.router.navigate([], {
        relativeTo: this.route,
        queryParams: { q: value.trim() || null },
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    }, DEBOUNCE_MS);
  }

  open(patient: Pick<PatientSummary, 'id'>): void {
    void this.router.navigate(['/app/pacientes', patient.id], { queryParamsHandling: 'preserve' });
  }

  reload(): void {
    void this.run(this.activeTerm());
  }

  async loadMore(): Promise<void> {
    const cursor = this.nextCursor();
    if (!cursor || this.loadingMore() || this.loading()) return;
    const mine = this.sequence;
    this.loadingMore.set(true);
    const result = await this.patients.search(this.activeTerm(), cursor);
    if (mine !== this.sequence) return;
    this.loadingMore.set(false);
    if (!result.ok) return;
    this.lastPageStart.set(this.found().length);
    this.found.update((rows) => [...rows, ...result.data.items]);
    this.nextCursor.set(result.data.nextCursor);
  }

  private async run(term: string): Promise<void> {
    const mine = ++this.sequence;
    this.loading.set(true);
    this.loadingMore.set(false);
    const result = await this.patients.search(term);
    if (mine !== this.sequence) return;
    this.loading.set(false);
    this.failed.set(!result.ok);
    this.lastPageStart.set(0);
    this.found.set(result.ok ? result.data.items : []);
    this.nextCursor.set(result.ok ? result.data.nextCursor : null);
  }
}
