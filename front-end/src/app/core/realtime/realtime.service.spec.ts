import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SessionStore } from '../session/session.store';
import {
  REALTIME_HUB_FACTORY,
  RealtimeService,
  type AgendaChangedEvent,
  type RealtimeHub,
} from './realtime.service';

class FakeHub implements RealtimeHub {
  handlers = new Map<string, (payload: unknown) => void>();
  reconnecting: (() => void)[] = [];
  reconnected: (() => void)[] = [];
  closed: (() => void)[] = [];
  started = 0;
  stopped = 0;
  failStart = false;

  constructor(readonly token: () => string) {}

  on(method: string, handler: (payload: unknown) => void): void {
    this.handlers.set(method, handler);
  }
  onreconnecting(cb: () => void): void {
    this.reconnecting.push(cb);
  }
  onreconnected(cb: () => void): void {
    this.reconnected.push(cb);
  }
  onclose(cb: () => void): void {
    this.closed.push(cb);
  }
  async start(): Promise<void> {
    this.started++;
    if (this.failStart) throw new Error('offline');
  }
  async stop(): Promise<void> {
    this.stopped++;
  }
  emit(method: string, payload: unknown): void {
    this.handlers.get(method)?.(payload);
  }
}

describe('RealtimeService', () => {
  const token = signal<string | null>(null);
  const permissions = signal<string[]>(['notifications.read']);
  const hubs: FakeHub[] = [];

  function setup() {
    token.set(null);
    permissions.set(['notifications.read']);
    hubs.length = 0;
    TestBed.configureTestingModule({
      providers: [
        {
          provide: SessionStore,
          useValue: {
            accessToken: token,
            activeUnit: signal({ id: 'unit-1' }),
            hasPermission: (p: string) => permissions().includes(p),
          },
        },
        {
          provide: REALTIME_HUB_FACTORY,
          useValue: (provider: () => string) => {
            const hub = new FakeHub(provider);
            hubs.push(hub);
            return hub;
          },
        },
      ],
    });
    return TestBed.inject(RealtimeService);
  }

  const flush = async () => {
    TestBed.tick();
    await vi.advanceTimersByTimeAsync(0);
    TestBed.tick();
  };

  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('stays idle while signed out', async () => {
    const service = setup();
    await flush();

    expect(hubs).toHaveLength(0);
    expect(service.state()).toBe('offline');
  });

  it('connects with the current token once signed in', async () => {
    const service = setup();
    token.set('t1');
    await flush();

    expect(hubs).toHaveLength(1);
    expect(hubs[0].token()).toBe('t1');
    expect(service.state()).toBe('connected');
  });

  it('does not connect without the notifications permission', async () => {
    setup();
    permissions.set([]);
    token.set('t1');
    await flush();

    expect(hubs).toHaveLength(0);
  });

  it('restarts the connection when the token changes', async () => {
    setup();
    token.set('t1');
    await flush();
    token.set('t2');
    await flush();

    expect(hubs[0].stopped).toBe(1);
    expect(hubs).toHaveLength(2);
    expect(hubs[1].token()).toBe('t2');
  });

  it('stops on logout', async () => {
    const service = setup();
    token.set('t1');
    await flush();
    token.set(null);
    await flush();

    expect(hubs[0].stopped).toBe(1);
    expect(service.state()).toBe('offline');
  });

  it('exposes reconnecting, emits connected again and recovers', async () => {
    const service = setup();
    const connected = vi.fn();
    service.connected$.subscribe(connected);
    token.set('t1');
    await flush();
    expect(connected).toHaveBeenCalledTimes(1);

    hubs[0].reconnecting.forEach((cb) => cb());
    expect(service.state()).toBe('reconnecting');
    hubs[0].reconnected.forEach((cb) => cb());
    expect(service.state()).toBe('connected');
    expect(connected).toHaveBeenCalledTimes(2);
  });

  it('retries every 30 s after the hub gives up', async () => {
    const service = setup();
    token.set('t1');
    await flush();

    hubs[0].closed.forEach((cb) => cb());
    expect(service.state()).toBe('offline');
    await vi.advanceTimersByTimeAsync(30_000);

    expect(hubs).toHaveLength(2);
    expect(service.state()).toBe('connected');
  });

  it('flags a long outage only after 10 s without connection', async () => {
    const service = setup();
    token.set('t1');
    await flush();

    hubs[0].reconnecting.forEach((cb) => cb());
    await vi.advanceTimersByTimeAsync(9_000);
    expect(service.longOffline()).toBe(false);
    await vi.advanceTimersByTimeAsync(1_500);
    expect(service.longOffline()).toBe(true);

    hubs[0].reconnected.forEach((cb) => cb());
    expect(service.longOffline()).toBe(false);
  });

  it('forwards notification and agendaChanged events', async () => {
    const service = setup();
    const notifications: unknown[] = [];
    const agenda: AgendaChangedEvent[] = [];
    service.notification$.subscribe((n) => notifications.push(n));
    service.agendaChanged$.subscribe((a) => agenda.push(a));
    token.set('t1');
    await flush();

    hubs[0].emit('notification', { id: 'n1', type: 'x', title: 'Oi' });
    hubs[0].emit('agendaChanged', { unitId: 'unit-1', date: '2026-12-24' });

    expect(notifications).toEqual([{ id: 'n1', type: 'x', title: 'Oi' }]);
    expect(agenda).toEqual([{ unitId: 'unit-1', date: '2026-12-24' }]);
  });
});
