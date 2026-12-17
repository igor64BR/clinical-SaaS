import { InjectionToken } from '@angular/core';
import { Capacitor } from '@capacitor/core';

/**
 * Where the refresh token lives between app starts.
 * Web: the httpOnly cookie holds it, so the store keeps nothing.
 * Native: the token comes in the response body and must be kept on the device.
 */
export interface RefreshTokenStore {
  /** True when requests must send `X-Client: native` and the token in the body. */
  readonly native: boolean;
  read(): Promise<string | null>;
  write(token: string | null): Promise<void>;
}

export class CookieRefreshTokenStore implements RefreshTokenStore {
  readonly native = false;

  async read(): Promise<string | null> {
    return null;
  }

  async write(): Promise<void> {
    // The server sets and clears the httpOnly cookie.
  }
}

/**
 * Native placeholder until the secure storage plugin lands with the first native build (D-69, Gate 1).
 * Keeps the token in memory only, so a native app restart asks for login again.
 */
export class InMemoryRefreshTokenStore implements RefreshTokenStore {
  readonly native = true;
  private token: string | null = null;

  async read(): Promise<string | null> {
    return this.token;
  }

  async write(token: string | null): Promise<void> {
    this.token = token;
  }
}

export const REFRESH_TOKEN_STORE = new InjectionToken<RefreshTokenStore>('REFRESH_TOKEN_STORE', {
  providedIn: 'root',
  factory: () =>
    Capacitor.isNativePlatform() ? new InMemoryRefreshTokenStore() : new CookieRefreshTokenStore(),
});
