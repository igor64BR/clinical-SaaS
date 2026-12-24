import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ToastController } from '@ionic/angular/toast-controller';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { Subject } from 'rxjs';
import { client } from '../../api/generated/client.gen';
import type { NotificationResponse } from '../../api/generated/types.gen';
import { API } from '../../../testing/msw/fixtures';
import { translocoTesting } from '../../i18n/testing';
import { RealtimeService } from '../realtime/realtime.service';
import { SessionStore } from '../session/session.store';
import { NotificationsService } from './notifications.service';

const server = setupServer();
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const item = (n: number, isRead = false): NotificationResponse => ({
  id: `n-${n}`,
  type: 'appointment.created',
  title: `Título ${n}`,
  body: 'Corpo',
  createdAt: '2026-12-24T10:00:00Z',
  isRead,
});

const page = (total: number, items: NotificationResponse[], number = 1) =>
  HttpResponse.json({ page: number, pageSize: 20, total, items });

const wait = (ms = 30) => new Promise((r) => setTimeout(r, ms));

describe('NotificationsService', () => {
  const realtime = {
    notification$: new Subject<{ id: string; type: string; title: string }>(),
    connected$: new Subject<void>(),
  };
  const toasts: string[] = [];
  let unreadCount = 3;

  function setup(hasUnit = true) {
    toasts.length = 0;
    unreadCount = 3;
    client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
    server.use(
      http.get(`${API}/api/notifications/unread-count`, () =>
        HttpResponse.json({ count: unreadCount }),
      ),
    );
    TestBed.configureTestingModule({
      imports: [translocoTesting()],
      providers: [
        { provide: RealtimeService, useValue: realtime },
        {
          provide: SessionStore,
          useValue: {
            hasPermission: () => true,
            activeUnit: signal(hasUnit ? { id: 'unit-1' } : null),
          },
        },
        {
          provide: ToastController,
          useValue: {
            create: async ({ message }: { message: string }) => ({
              present: async () => void toasts.push(message),
            }),
          },
        },
      ],
    });
    const service = TestBed.inject(NotificationsService);
    TestBed.tick();
    return service;
  }

  it('loads the unread counter when the session can read notifications', async () => {
    const service = setup();
    await wait();
    expect(service.unread()).toBe(3);
  });

  it('stays at zero and disabled without tenant', async () => {
    const service = setup(false);
    await wait();
    expect(service.enabled()).toBe(false);
    expect(service.unread()).toBe(0);
  });

  it('refreshes the counter on reconnect', async () => {
    const service = setup();
    await wait();
    unreadCount = 7;
    realtime.connected$.next();
    await wait();
    expect(service.unread()).toBe(7);
  });

  it('an incoming notification raises the counter and shows a toast with the title', async () => {
    const service = setup();
    await wait();
    realtime.notification$.next({ id: 'n-9', type: 'x', title: 'Consulta agendada' });
    await wait();
    expect(service.unread()).toBe(4);
    expect(toasts).toEqual(['Consulta agendada']);
  });

  it('prepends an incoming notification when the list is open', async () => {
    const service = setup();
    server.use(http.get(`${API}/api/notifications`, () => page(1, [item(1)])));
    await service.loadFirstPage();
    server.use(http.get(`${API}/api/notifications`, () => page(2, [item(9), item(1)])));
    realtime.notification$.next({ id: 'n-9', type: 'x', title: 'Título 9' });
    await wait();
    expect(service.items().map((n) => n.id)).toEqual(['n-9', 'n-1']);
  });

  it('paginates: loads the next page and stops at the total', async () => {
    const pages: number[] = [];
    const service = setup();
    server.use(
      http.get(`${API}/api/notifications`, ({ request }) => {
        const number = Number(new URL(request.url).searchParams.get('page'));
        pages.push(number);
        const items = number === 1 ? Array.from({ length: 20 }, (_, i) => item(i)) : [item(100)];
        return page(21, items, number);
      }),
    );
    await service.loadFirstPage();
    expect(service.hasMore()).toBe(true);
    await service.loadMore();
    await service.loadMore();
    expect(service.items()).toHaveLength(21);
    expect(pages).toEqual([1, 2]);
    expect(service.hasMore()).toBe(false);
  });

  it('marks one read, lowers the counter by one and calls the API', async () => {
    let called = '';
    const service = setup();
    server.use(
      http.get(`${API}/api/notifications`, () => page(2, [item(1), item(2, true)])),
      http.post(`${API}/api/notifications/:id/read`, ({ params }) => {
        called = String(params['id']);
        return new HttpResponse(null, { status: 204 });
      }),
    );
    await wait();
    await service.loadFirstPage();
    await service.markRead('n-1');
    await service.markRead('n-2');
    expect(called).toBe('n-1');
    expect(service.unread()).toBe(2);
    expect(service.items()[0].isRead).toBe(true);
  });

  it('rolls back and warns when marking read fails', async () => {
    const service = setup();
    server.use(
      http.get(`${API}/api/notifications`, () => page(1, [item(1)])),
      http.post(`${API}/api/notifications/:id/read`, () => new HttpResponse(null, { status: 500 })),
    );
    await wait();
    await service.loadFirstPage();
    await service.markRead('n-1');
    expect(service.unread()).toBe(3);
    expect(service.items()[0].isRead).toBe(false);
    expect(toasts[0]).toContain('Não foi possível');
  });

  it('marks all read and zeroes the counter', async () => {
    const service = setup();
    server.use(
      http.get(`${API}/api/notifications`, () => page(2, [item(1), item(2)])),
      http.post(`${API}/api/notifications/read-all`, () => new HttpResponse(null, { status: 204 })),
    );
    await wait();
    await service.loadFirstPage();
    await service.markAllRead();
    expect(service.unread()).toBe(0);
    expect(service.items().every((n) => n.isRead)).toBe(true);
  });

  it('reports an error status when the list fails', async () => {
    const service = setup();
    server.use(http.get(`${API}/api/notifications`, () => new HttpResponse(null, { status: 500 })));
    await service.loadFirstPage();
    expect(service.status()).toBe('error');
  });
});
