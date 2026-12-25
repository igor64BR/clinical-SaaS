import {
  computed,
  DestroyRef,
  effect,
  inject,
  Injectable,
  InjectionToken,
  signal,
  untracked,
} from '@angular/core';
import { HubConnectionBuilder } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { SessionStore } from '../session/session.store';

export type RealtimeState = 'connected' | 'reconnecting' | 'offline';

export interface NotificationEvent {
  id: string;
  type: string;
  title: string;
}

export interface RefundDueEvent {
  unitId: string;
  appointmentId: string;
  amountCents: number;
}

export interface AgendaChangedEvent {
  unitId: string;
  date: string;
}

/** Minimal slice of the SignalR connection the service needs (a fake in tests). */
export interface RealtimeHub {
  on(method: string, handler: (payload: unknown) => void): void;
  onreconnecting(callback: () => void): void;
  onreconnected(callback: () => void): void;
  onclose(callback: () => void): void;
  start(): Promise<void>;
  stop(): Promise<void>;
}

export type RealtimeHubFactory = (accessToken: () => string) => RealtimeHub;

export const HUB_PATH = '/hubs/notifications';
const RECONNECT_DELAYS_MS = [0, 2_000, 5_000, 10_000, 30_000];
const RETRY_MS = 30_000;
const LONG_OFFLINE_MS = 10_000;

export const REALTIME_HUB_FACTORY = new InjectionToken<RealtimeHubFactory>('REALTIME_HUB_FACTORY', {
  providedIn: 'root',
  factory: () => (accessToken) =>
    new HubConnectionBuilder()
      .withUrl(HUB_PATH, { accessTokenFactory: accessToken })
      .withAutomaticReconnect(RECONNECT_DELAYS_MS)
      .build() as RealtimeHub,
});

/**
 * One SignalR connection per signed-in team account. Reconnects by itself (and every 30 s once
 * the hub gives up) and restarts when the access token changes so the groups match the token.
 */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly session = inject(SessionStore);
  private readonly createHub = inject(REALTIME_HUB_FACTORY);

  private readonly stateSignal = signal<RealtimeState>('offline');
  private readonly enabledSignal = signal(false);
  private readonly longOfflineSignal = signal(false);

  readonly state = this.stateSignal.asReadonly();
  /** No connection for more than 10 s while a connection is wanted. */
  readonly longOffline = this.longOfflineSignal.asReadonly();
  readonly notification$ = new Subject<NotificationEvent>();
  readonly agendaChanged$ = new Subject<AgendaChangedEvent>();
  readonly refundDue$ = new Subject<RefundDueEvent>();
  /** Fires on the first connection and on every reconnection: events may have been missed. */
  readonly connected$ = new Subject<void>();

  private readonly allowed = computed(
    () =>
      this.session.accessToken() !== null &&
      this.session.activeUnit() !== null &&
      this.session.hasPermission('notifications.read'),
  );

  private hub: RealtimeHub | null = null;
  private generation = 0;
  private chain: Promise<void> = Promise.resolve();
  private retryTimer: ReturnType<typeof setTimeout> | undefined;
  private offlineTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    effect(() => {
      const token = this.allowed() ? this.session.accessToken() : null;
      untracked(() => this.restart(token));
    });
    inject(DestroyRef).onDestroy(() => this.restart(null));
  }

  private restart(token: string | null): void {
    const generation = ++this.generation;
    clearTimeout(this.retryTimer);
    this.chain = this.chain.then(async () => {
      const previous = this.hub;
      this.hub = null;
      await previous?.stop().catch(() => undefined);
      if (generation !== this.generation) return;
      if (token === null) {
        this.enabledSignal.set(false);
        this.setState('offline');
        return;
      }
      this.enabledSignal.set(true);
      await this.connect(generation);
    });
  }

  private async connect(generation: number): Promise<void> {
    const hub = this.createHub(() => this.session.accessToken() ?? '');
    this.hub = hub;
    hub.on('notification', (payload) => this.notification$.next(payload as NotificationEvent));
    hub.on('agendaChanged', (payload) => this.agendaChanged$.next(payload as AgendaChangedEvent));
    hub.on('refundDue', (payload) => this.refundDue$.next(payload as RefundDueEvent));
    hub.onreconnecting(() => this.setState('reconnecting'));
    hub.onreconnected(() => this.markConnected());
    hub.onclose(() => {
      if (generation !== this.generation) return;
      this.setState('offline');
      this.scheduleRetry(generation);
    });
    this.setState('reconnecting');
    try {
      await hub.start();
      if (generation !== this.generation) return;
      this.markConnected();
    } catch {
      if (generation !== this.generation) return;
      this.setState('offline');
      this.scheduleRetry(generation);
    }
  }

  private setState(state: RealtimeState): void {
    this.stateSignal.set(state);
    this.watchOutage(state !== 'connected' && this.enabledSignal());
  }

  private markConnected(): void {
    this.setState('connected');
    this.connected$.next();
  }

  private scheduleRetry(generation: number): void {
    clearTimeout(this.retryTimer);
    this.retryTimer = setTimeout(() => {
      if (generation !== this.generation) return;
      this.chain = this.chain.then(async () => {
        if (generation !== this.generation) return;
        await this.hub?.stop().catch(() => undefined);
        await this.connect(generation);
      });
    }, RETRY_MS);
  }

  private watchOutage(offline: boolean): void {
    clearTimeout(this.offlineTimer);
    if (!offline) {
      this.longOfflineSignal.set(false);
      return;
    }
    this.offlineTimer = setTimeout(() => this.longOfflineSignal.set(true), LONG_OFFLINE_MS);
  }
}
