import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import type { NotificationResponse } from '../../api/generated/types.gen';
import {
  NotificationsService,
  type ListStatus,
} from '../../core/notifications/notifications.service';
import { NotificationsPage } from './notifications.page';

const item = (id: string, isRead: boolean): NotificationResponse => ({
  id,
  type: 'appointment.created',
  title: `Título ${id}`,
  body: 'Corpo',
  createdAt: new Date().toISOString(),
  isRead,
});

function render(status: ListStatus, items: NotificationResponse[], unread = 0) {
  const service = {
    status: signal(status),
    items: signal(items),
    unread: signal(unread),
    hasMore: signal(false),
    loadFirstPage: vi.fn(async () => undefined),
    loadMore: vi.fn(async () => undefined),
    markRead: vi.fn(async () => undefined),
    markAllRead: vi.fn(async () => undefined),
  };
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [{ provide: NotificationsService, useValue: service }],
  });
  const fixture = TestBed.createComponent(NotificationsPage);
  fixture.detectChanges();
  return { el: fixture.nativeElement as HTMLElement, service };
}

describe('NotificationsPage', () => {
  it('loads the first page on open and shows a skeleton while loading', () => {
    const { el, service } = render('loading', []);
    expect(service.loadFirstPage).toHaveBeenCalled();
    expect(el.querySelector('app-skeleton-list')).not.toBeNull();
  });

  it('shows the empty state', () => {
    expect(render('ready', []).el.textContent).toContain('Nada por aqui');
  });

  it('shows an error with retry', () => {
    expect(render('error', []).el.querySelector('app-error-state [role=alert]')).not.toBeNull();
  });

  it('marks unread items and marks one read on tap', () => {
    const { el, service } = render('ready', [item('a', false), item('b', true)], 1);
    const rows = el.querySelectorAll<HTMLButtonElement>('.item');
    expect(rows[0].classList.contains('item--unread')).toBe(true);
    expect(rows[0].textContent).toContain('Não lida');
    expect(rows[1].classList.contains('item--unread')).toBe(false);
    rows[0].click();
    expect(service.markRead).toHaveBeenCalledWith('a');
  });

  it('mark all is disabled with nothing unread', () => {
    const { el } = render('ready', [item('a', true)], 0);
    expect(el.querySelector<HTMLIonButtonElement>('.app-page__actions ion-button')?.disabled).toBe(
      true,
    );
  });

  it('mark all calls the service when something is unread', () => {
    const { el, service } = render('ready', [item('a', false)], 1);
    el.querySelector<HTMLElement>('.app-page__actions ion-button')!.click();
    expect(service.markAllRead).toHaveBeenCalled();
  });
});
