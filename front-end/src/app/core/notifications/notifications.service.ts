import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ToastController } from '@ionic/angular/toast-controller';
import { TranslocoService } from '@jsverse/transloco';
import {
  getApiNotifications,
  getApiNotificationsUnreadCount,
  postApiNotificationsByIdRead,
  postApiNotificationsReadAll,
} from '../../api/generated/sdk.gen';
import type { NotificationResponse } from '../../api/generated/types.gen';
import { RealtimeService, type NotificationEvent } from '../realtime/realtime.service';
import { SessionStore } from '../session/session.store';

export const PAGE_SIZE = 20;
export type ListStatus = 'idle' | 'loading' | 'ready' | 'error';

/** Unread counter and history of the signed-in account. The server owns the data; this is a cache. */
@Injectable({ providedIn: 'root' })
export class NotificationsService {
  private readonly session = inject(SessionStore);
  private readonly realtime = inject(RealtimeService);
  private readonly toasts = inject(ToastController);
  private readonly transloco = inject(TranslocoService);

  private readonly unreadSignal = signal(0);
  private readonly itemsSignal = signal<NotificationResponse[]>([]);
  private readonly statusSignal = signal<ListStatus>('idle');
  private readonly totalSignal = signal(0);
  private page = 0;
  private loadingMore = false;

  readonly unread = this.unreadSignal.asReadonly();
  readonly items = this.itemsSignal.asReadonly();
  readonly status = this.statusSignal.asReadonly();
  readonly hasMore = computed(() => this.itemsSignal().length < this.totalSignal());
  /** Bell is shown only with the permission and an active unit (tenant). */
  readonly enabled = computed(
    () => this.session.hasPermission('notifications.read') && this.session.activeUnit() !== null,
  );

  constructor() {
    effect(() => {
      const enabled = this.enabled();
      untracked(() => (enabled ? void this.refreshCount() : this.reset()));
    });
    this.realtime.connected$.pipe(takeUntilDestroyed()).subscribe(() => void this.refreshCount());
    this.realtime.notification$.pipe(takeUntilDestroyed()).subscribe((e) => this.received(e));
  }

  async refreshCount(): Promise<void> {
    if (!this.enabled()) return;
    const { data } = await getApiNotificationsUnreadCount();
    if (data) this.unreadSignal.set(Number(data.count));
  }

  async loadFirstPage(): Promise<void> {
    this.statusSignal.set('loading');
    this.page = 0;
    const ok = await this.fetchPage(1, true);
    this.statusSignal.set(ok ? 'ready' : 'error');
  }

  /** Returns false when there is nothing more to load or a load is already running. */
  async loadMore(): Promise<void> {
    if (this.loadingMore || !this.hasMore() || this.statusSignal() !== 'ready') return;
    this.loadingMore = true;
    try {
      await this.fetchPage(this.page + 1, false);
    } finally {
      this.loadingMore = false;
    }
  }

  async markRead(id: string): Promise<void> {
    const target = this.itemsSignal().find((n) => n.id === id);
    if (!target || target.isRead) return;
    this.setRead(id, true);
    this.unreadSignal.update((n) => Math.max(0, n - 1));
    const { response } = await postApiNotificationsByIdRead({ path: { id } });
    if (!response?.ok) {
      this.setRead(id, false);
      this.unreadSignal.update((n) => n + 1);
      await this.toast(this.transloco.translate('notifications.markFailed'));
    }
  }

  async markAllRead(): Promise<void> {
    const { response } = await postApiNotificationsReadAll();
    if (!response?.ok) {
      await this.toast(this.transloco.translate('notifications.markFailed'));
      return;
    }
    this.itemsSignal.update((list) => list.map((n) => ({ ...n, isRead: true })));
    this.unreadSignal.set(0);
  }

  private async fetchPage(page: number, replace: boolean): Promise<boolean> {
    const { data } = await getApiNotifications({ query: { page, pageSize: PAGE_SIZE } });
    if (!data) return false;
    this.page = Number(data.page);
    this.totalSignal.set(Number(data.total));
    this.itemsSignal.update((list) => {
      const known = new Set(replace ? [] : list.map((n) => n.id));
      const fresh = data.items.filter((n) => !known.has(n.id));
      return replace ? fresh : [...list, ...fresh];
    });
    return true;
  }

  private received(event: NotificationEvent): void {
    this.unreadSignal.update((n) => n + 1);
    if (this.statusSignal() === 'ready' && !this.itemsSignal().some((n) => n.id === event.id)) {
      const item: NotificationResponse = {
        id: event.id,
        type: event.type,
        title: event.title,
        body: '',
        createdAt: new Date().toISOString(),
        isRead: false,
      };
      this.itemsSignal.update((list) => [item, ...list]);
      this.totalSignal.update((n) => n + 1);
      // The event carries no body: reload the first page quietly to get it.
      void this.fetchPage(1, true);
    }
    void this.toast(event.title);
  }

  private setRead(id: string, isRead: boolean): void {
    this.itemsSignal.update((list) => list.map((n) => (n.id === id ? { ...n, isRead } : n)));
  }

  private reset(): void {
    this.unreadSignal.set(0);
    this.itemsSignal.set([]);
    this.totalSignal.set(0);
    this.statusSignal.set('idle');
  }

  private async toast(message: string): Promise<void> {
    const toast = await this.toasts.create({ message, duration: 4000, position: 'top' });
    await toast.present();
  }
}
