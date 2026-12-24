import { ChangeDetectionStrategy, Component, inject, OnInit } from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonInfiniteScroll } from '@ionic/angular/ion-infinite-scroll';
import { IonInfiniteScrollContent } from '@ionic/angular/ion-infinite-scroll-content';
import { TranslocoDirective } from '@jsverse/transloco';
import { NotificationsService } from '../../core/notifications/notifications.service';
import { relativeTime } from '../../core/notifications/relative-time';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';

/** Notification history of the account: newest first, tap marks read, "mark all" clears the counter. */
@Component({
  selector: 'app-notifications',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    IonContent,
    IonButton,
    IonInfiniteScroll,
    IonInfiniteScrollContent,
    TranslocoDirective,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
  ],
  styleUrl: './notifications.page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content
        ><main class="app-page">
          <header class="app-page__head">
            <h1 class="app-page__title">{{ t('notifications.title') }}</h1>
            <div class="app-page__actions">
              <ion-button
                fill="outline"
                [disabled]="service.unread() === 0"
                (click)="service.markAllRead()"
              >
                {{ t('notifications.markAll') }}
              </ion-button>
            </div>
          </header>

          @switch (service.status()) {
            @case ('error') {
              <app-error-state (retry)="service.loadFirstPage()" />
            }
            @case ('ready') {
              @if (service.items().length === 0) {
                <app-empty-state
                  icon="bell"
                  [title]="t('notifications.emptyTitle')"
                  [description]="t('notifications.emptyText')"
                />
              } @else {
                <ul class="list">
                  @for (n of service.items(); track n.id) {
                    <li>
                      <button
                        type="button"
                        class="item"
                        [class.item--unread]="!n.isRead"
                        (click)="service.markRead(n.id)"
                      >
                        <span class="item__dot" aria-hidden="true"></span>
                        <span class="item__body">
                          @if (!n.isRead) {
                            <span class="sr-only">{{ t('notifications.unreadMarker') }}: </span>
                          }
                          <span class="item__title">{{ n.title }}</span>
                          @if (n.body) {
                            <span class="item__text">{{ n.body }}</span>
                          }
                          <time class="item__time" [attr.datetime]="n.createdAt">{{
                            when(n.createdAt)
                          }}</time>
                        </span>
                      </button>
                    </li>
                  }
                </ul>
                <ion-infinite-scroll
                  [disabled]="!service.hasMore()"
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
              <app-skeleton-list [rows]="5" />
            }
          }</main
      ></ion-content>
    </ng-container>
  `,
})
export class NotificationsPage implements OnInit {
  protected readonly service = inject(NotificationsService);

  ngOnInit(): void {
    void this.service.loadFirstPage();
  }

  protected when(iso: string): string {
    return relativeTime(iso);
  }

  protected async more(event: Event): Promise<void> {
    await this.service.loadMore();
    await (event.target as HTMLIonInfiniteScrollElement).complete();
  }
}
