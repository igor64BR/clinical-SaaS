import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { IonContent } from '@ionic/angular/ion-content';
import { IonInfiniteScroll } from '@ionic/angular/ion-infinite-scroll';
import { IonInfiniteScrollContent } from '@ionic/angular/ion-infinite-scroll-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { AccessLogItem } from '../../api/generated/types.gen';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { PrivacyService } from './privacy.service';
import { formatDateTime } from './privacy-rules';

/** Who accessed my data: newest first, infinite scroll, never clinical content (RF-PAC-12). */
@Component({
  selector: 'app-access-log',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonInfiniteScroll,
    IonInfiniteScrollContent,
    AppEmptyState,
    AppErrorState,
    AppInnerHeader,
    AppSkeletonList,
  ],
  styles: `
    :host {
      display: block;
    }
    .page {
      max-width: 720px;
    }
    ul {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .card {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-1);
      padding: var(--app-space-3) var(--app-space-4);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
      overflow-wrap: anywhere;
    }
    .who {
      font-weight: 600;
    }
    .meta {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
    .lead {
      margin: 0 0 var(--app-space-4);
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <app-inner-header [title]="t('privacy.accessLog.title')" backLink="/app/perfil" />
          <p class="lead">{{ t('privacy.accessLog.lead') }}</p>
          @switch (status()) {
            @case ('error') {
              <app-error-state (retry)="loadFirst()" />
            }
            @case ('ready') {
              @if (items().length === 0) {
                <app-empty-state
                  icon="shield-check"
                  [title]="t('privacy.accessLog.emptyTitle')"
                  [description]="t('privacy.accessLog.emptyText')"
                />
              } @else {
                <ul>
                  @for (item of items(); track $index) {
                    <li class="card">
                      <span class="who">{{
                        item.professionalName || t('privacy.accessLog.unknown')
                      }}</span>
                      <span class="meta">{{ roleAndUnit(item, t) }}</span>
                      <span class="meta">{{
                        t('privacy.accessLog.kind.' + kindOf(item)) +
                          ' · ' +
                          t('privacy.accessLog.action.' + actionOf(item))
                      }}</span>
                      <time class="meta" [attr.datetime]="item.occurredAt">{{
                        when(item.occurredAt)
                      }}</time>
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
              <app-skeleton-list [rows]="5" />
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class AccessLogPage implements OnInit {
  private readonly privacy = inject(PrivacyService);

  protected readonly items = signal<AccessLogItem[]>([]);
  protected readonly status = signal<'loading' | 'ready' | 'error'>('loading');
  protected readonly hasMore = signal(false);
  private page = 0;

  ngOnInit(): void {
    void this.loadFirst();
  }

  async loadFirst(): Promise<void> {
    this.status.set('loading');
    this.page = 0;
    this.items.set([]);
    if (await this.loadNext()) this.status.set('ready');
    else this.status.set('error');
  }

  protected async more(event: Event): Promise<void> {
    await this.loadNext();
    await (event.target as HTMLIonInfiniteScrollElement).complete();
  }

  private async loadNext(): Promise<boolean> {
    const result = await this.privacy.accessLog(this.page + 1);
    if (!result.ok) return false;
    this.page += 1;
    this.items.update((current) => [...current, ...result.data.items]);
    this.hasMore.set(this.items().length < Number(result.data.total));
    return true;
  }

  protected when(iso: string): string {
    return formatDateTime(iso);
  }

  protected kindOf(item: AccessLogItem): string {
    return item.kind === 'clinical' ? 'clinical' : 'registry';
  }

  protected actionOf(item: AccessLogItem): string {
    return item.action === 'read' ? 'read' : 'write';
  }

  protected roleAndUnit(item: AccessLogItem, t: (key: string) => string): string {
    const role = item.role ? t(`roles.${item.role}`) : '';
    return [role, item.unitName].filter(Boolean).join(' · ');
  }
}
