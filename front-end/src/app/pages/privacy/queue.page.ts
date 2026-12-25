import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { IonContent } from '@ionic/angular/ion-content';
import { IonInfiniteScroll } from '@ionic/angular/ion-infinite-scroll';
import { IonInfiniteScrollContent } from '@ionic/angular/ion-infinite-scroll-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { PrivacyRequestResponse } from '../../api/generated/types.gen';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppSegmented, type SegmentedOption } from '../../ui/segmented/segmented.component';
import { PrivacyService } from './privacy.service';
import type { RequestStatus } from './privacy-rules';
import { PrivacyRequestCard } from './request-card.component';

/** Staff queue of data-subject requests (privacy-requests.manage): filter by status, deadline highlighted. */
@Component({
  selector: 'app-privacy-queue',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonInfiniteScroll,
    IonInfiniteScrollContent,
    AppEmptyState,
    AppErrorState,
    AppSegmented,
    AppSkeletonList,
    PrivacyRequestCard,
  ],
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-4);
      max-width: 720px;
    }
    .page .app-page__title {
      margin: 0;
    }
    ul {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <h1 class="app-page__title">{{ t('nav.pedidos-lgpd') }}</h1>
          <app-segmented
            [options]="options()"
            [ariaLabel]="t('privacy.queue.filter')"
            [value]="filter()"
            (valueChange)="select($event)"
          />
          @switch (state()) {
            @case ('forbidden') {
              <app-empty-state
                icon="lock"
                [title]="t('forbidden.title')"
                [description]="t('forbidden.message')"
              />
            }
            @case ('error') {
              <app-error-state (retry)="loadFirst()" />
            }
            @case ('ready') {
              @if (items().length === 0) {
                <app-empty-state
                  icon="inbox"
                  [title]="t('privacy.queue.emptyTitle')"
                  [description]="t('privacy.queue.emptyText')"
                />
              } @else {
                <ul>
                  @for (r of items(); track r.id) {
                    <li>
                      <app-privacy-request-card
                        [request]="r"
                        [staff]="true"
                        [link]="true"
                        (activate)="open($event)"
                      />
                    </li>
                  }
                </ul>
                <ion-infinite-scroll
                  [disabled]="!hasMore()"
                  (ionInfinite)="more($event)"
                  threshold="200px"
                >
                  <ion-infinite-scroll-content
                    [loadingText]="t('notifications.loadingMore')"
                  ></ion-infinite-scroll-content>
                </ion-infinite-scroll>
              }
            }
            @default {
              <app-skeleton-list [rows]="4" />
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class PrivacyQueuePage implements OnInit {
  private readonly privacy = inject(PrivacyService);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);

  protected readonly filter = signal<RequestStatus>('open');
  protected readonly items = signal<PrivacyRequestResponse[]>([]);
  protected readonly state = signal<'loading' | 'ready' | 'error' | 'forbidden'>('loading');
  protected readonly hasMore = signal(false);
  private page = 0;

  protected readonly options = (): SegmentedOption[] =>
    (['open', 'done', 'rejected'] as const).map((value) => ({
      value,
      label: this.transloco.translate(`privacy.queue.filters.${value}`),
    }));

  ngOnInit(): void {
    void this.loadFirst();
  }

  protected select(value: string): void {
    this.filter.set(value as RequestStatus);
    void this.loadFirst();
  }

  async loadFirst(): Promise<void> {
    this.state.set('loading');
    this.page = 0;
    this.items.set([]);
    const forbidden = await this.loadNext();
    this.state.set(forbidden === 'ok' ? 'ready' : forbidden);
  }

  protected async more(event: Event): Promise<void> {
    await this.loadNext();
    await (event.target as HTMLIonInfiniteScrollElement).complete();
  }

  private async loadNext(): Promise<'ok' | 'error' | 'forbidden'> {
    const wanted = this.filter();
    const result = await this.privacy.queue(wanted, this.page + 1);
    if (wanted !== this.filter()) return 'ok';
    if (!result.ok) return result.status === 403 ? 'forbidden' : 'error';
    this.page += 1;
    this.items.update((current) => [...current, ...result.data.items]);
    this.hasMore.set(this.items().length < Number(result.data.total));
    return 'ok';
  }

  protected open(request: PrivacyRequestResponse): void {
    void this.router.navigate(['/app/pedidos-lgpd', request.id]);
  }
}
