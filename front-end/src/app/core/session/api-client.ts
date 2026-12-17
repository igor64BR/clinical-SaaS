import {
  inject,
  provideAppInitializer,
  type EnvironmentProviders,
  makeEnvironmentProviders,
} from '@angular/core';
import { client } from '../../api/generated/client.gen';
import { SessionStore } from './session.store';

const NO_RETRY_PATHS = ['/api/auth/login', '/api/auth/refresh', '/api/auth/logout'];

/**
 * Wraps fetch for the generated client: adds the bearer token and `X-Client: native`, and on 401
 * renews once (shared with concurrent callers) and repeats the request with the new token.
 */
export function createSessionFetch(session: SessionStore, baseFetch: typeof fetch): typeof fetch {
  const send = (request: Request): Promise<Response> => {
    const token = session.accessToken();
    if (token) request.headers.set('Authorization', `Bearer ${token}`);
    if (session.native) request.headers.set('X-Client', 'native');
    return baseFetch(request);
  };

  return async (input: RequestInfo | URL, init?: RequestInit): Promise<Response> => {
    const request = new Request(input, init);
    const retry = request.clone();
    const response = await send(request);
    const path = new URL(request.url, 'http://localhost').pathname;
    if (response.status !== 401 || NO_RETRY_PATHS.includes(path)) {
      return response;
    }

    return (await session.refresh()) ? send(retry) : response;
  };
}

/** Configures the generated client once: relative base URL (dev proxy / same origin) and the session fetch. */
export function provideApiClient(
  baseUrl = '',
  baseFetch: typeof fetch = (...args) => globalThis.fetch(...args),
): EnvironmentProviders {
  return makeEnvironmentProviders([
    provideAppInitializer(() => {
      const session = inject(SessionStore);
      client.setConfig({
        baseUrl,
        credentials: 'same-origin',
        fetch: createSessionFetch(session, baseFetch),
      });
    }),
  ]);
}

/** Boot: silent refresh so a reload keeps the session without flashing the login screen. */
export function provideSessionRestore(): EnvironmentProviders {
  return makeEnvironmentProviders([
    provideAppInitializer(() =>
      inject(SessionStore)
        .restore()
        .then(() => undefined),
    ),
  ]);
}
