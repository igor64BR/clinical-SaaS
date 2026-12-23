import { computed, inject, Injectable, signal } from '@angular/core';
import {
  getApiMeContext,
  postApiAuthLogin,
  postApiAuthLogout,
  postApiAuthLogoutAll,
  postApiAuthRefresh,
  postApiAuthSelectOrganization,
  postApiAuthSwitchUnit,
} from '../../api/generated/sdk.gen';
import type {
  MeContextResponse,
  OrganizationDto,
  SessionResponse,
} from '../../api/generated/types.gen';
import { REFRESH_TOKEN_STORE } from './refresh-token-store';

export type LoginOutcome =
  | 'signed-in'
  | 'choose-organization'
  | 'invalid-credentials'
  | 'too-many-attempts'
  | 'failed';

/**
 * Session state in signals. The access token lives only here (memory); the refresh token lives
 * in the httpOnly cookie (web) or in the RefreshTokenStore (native).
 */
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly refreshStore = inject(REFRESH_TOKEN_STORE);
  private readonly token = signal<string | null>(null);
  private readonly organizationsState = signal<OrganizationDto[]>([]);
  private readonly organizationIdState = signal<string | null>(null);
  private readonly contextState = signal<MeContextResponse | null>(null);
  private refreshInFlight: Promise<boolean> | null = null;

  readonly accessToken = this.token.asReadonly();
  readonly organizations = this.organizationsState.asReadonly();
  readonly context = this.contextState.asReadonly();
  readonly isAuthenticated = computed(() => this.token() !== null);
  readonly hasOrganization = computed(() => this.organizationIdState() !== null);
  readonly userId = computed(() => this.contextState()?.user.id ?? null);
  readonly permissions = computed(() => new Set(this.contextState()?.permissions ?? []));
  readonly roles = computed(() => this.contextState()?.roles ?? []);
  readonly accountKind = computed(() => this.contextState()?.accountKind ?? null);
  readonly activeUnit = computed(() => this.contextState()?.activeUnit ?? null);

  /** True when the client must identify itself as native (`X-Client: native`). */
  get native(): boolean {
    return this.refreshStore.native;
  }

  hasPermission(permission: string): boolean {
    return this.permissions().has(permission);
  }

  async login(email: string, password: string): Promise<LoginOutcome> {
    const { data, response } = await postApiAuthLogin({ body: { email, password } });
    if (!data) {
      if (response?.status === 401) return 'invalid-credentials';
      if (response?.status === 429) return 'too-many-attempts';
      return 'failed';
    }

    await this.apply(data);
    if (data.organizationId === null && data.organizations.length > 1) {
      return 'choose-organization';
    }

    return (await this.loadContext()) ? 'signed-in' : 'failed';
  }

  async selectOrganization(organizationId: string): Promise<boolean> {
    const { data } = await postApiAuthSelectOrganization({ body: { organizationId } });
    if (!data) return false;
    this.contextState.set(null);
    await this.apply(data);
    return this.loadContext();
  }

  async switchUnit(unitId: string): Promise<boolean> {
    const { data } = await postApiAuthSwitchUnit({ body: { unitId } });
    if (!data) return false;
    await this.apply(data);
    return this.loadContext();
  }

  /**
   * Renews the access token. Concurrent callers share one request: the back end treats a reused
   * refresh token as theft and revokes the whole family.
   */
  refresh(): Promise<boolean> {
    this.refreshInFlight ??= this.doRefresh().finally(() => (this.refreshInFlight = null));
    return this.refreshInFlight;
  }

  /** Boot: silent refresh, then the context. False means the user must sign in. */
  async restore(): Promise<boolean> {
    if (!(await this.refresh())) return false;
    return this.hasOrganization() || this.organizations().length <= 1 ? this.loadContext() : true;
  }

  async loadContext(): Promise<boolean> {
    const { data } = await getApiMeContext();
    if (!data) return false;
    this.contextState.set(data);
    return true;
  }

  async logout(): Promise<void> {
    const refreshToken = await this.refreshStore.read();
    await postApiAuthLogout({ body: { refreshToken } }).catch(() => undefined);
    await this.clear();
  }

  async logoutAll(): Promise<void> {
    await postApiAuthLogoutAll().catch(() => undefined);
    await this.clear();
  }

  async clear(): Promise<void> {
    this.token.set(null);
    this.organizationsState.set([]);
    this.organizationIdState.set(null);
    this.contextState.set(null);
    await this.refreshStore.write(null);
  }

  private async doRefresh(): Promise<boolean> {
    const refreshToken = await this.refreshStore.read();
    if (this.refreshStore.native && !refreshToken) return false;

    const { data } = await postApiAuthRefresh({ body: { refreshToken } }).catch(() => ({
      data: undefined,
    }));
    if (!data) {
      await this.clear();
      return false;
    }

    await this.apply(data);
    return true;
  }

  private async apply(session: SessionResponse): Promise<void> {
    this.token.set(session.accessToken);
    this.organizationsState.set(session.organizations);
    this.organizationIdState.set(session.organizationId);
    if (session.refreshToken) {
      await this.refreshStore.write(session.refreshToken);
    }
  }
}
