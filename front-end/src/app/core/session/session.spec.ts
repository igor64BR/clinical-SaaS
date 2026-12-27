import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, type UrlTree } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import type { PostApiAuthLoginResponse } from '../../api/generated/types.gen';
import { API, context, session } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { createSessionFetch } from './api-client';
import { authGuard, homeRedirectGuard, orgGuard, permissionGuard, platformGuard } from './guards';
import { InMemoryRefreshTokenStore, REFRESH_TOKEN_STORE } from './refresh-token-store';
import { SessionStore } from './session.store';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function setup(native = false): SessionStore {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      ...(native
        ? [{ provide: REFRESH_TOKEN_STORE, useValue: new InMemoryRefreshTokenStore() }]
        : []),
    ],
  });
  const store = TestBed.inject(SessionStore);
  client.setConfig({
    baseUrl: API,
    fetch: createSessionFetch(store, (...a) => globalThis.fetch(...a)),
  });
  return store;
}

describe('SessionStore', () => {
  it('signs in and loads the context', async () => {
    const store = setup();
    expect(await store.login('admin@test.com', 'pw')).toBe('signed-in');
    expect(store.accessToken()).toBe('access-1');
    expect(store.hasPermission('units.manage')).toBe(true);
  });

  it('asks to choose an organization when the user has several and none is active', async () => {
    server.use(
      http.post<never, never, PostApiAuthLoginResponse>(`${API}/api/auth/login`, () =>
        HttpResponse.json(
          session({
            organizationId: null,
            unitId: null,
            organizations: [
              { id: 'org-1', name: 'Um', slug: 'um' },
              { id: 'org-2', name: 'Dois', slug: 'dois' },
            ],
          }),
        ),
      ),
    );
    const store = setup();
    expect(await store.login('multiorg@test.com', 'pw')).toBe('choose-organization');
    expect(store.context()).toBeNull();
  });

  it('maps 401 and 429 to distinct outcomes', async () => {
    const store = setup();
    server.use(http.post(`${API}/api/auth/login`, () => new HttpResponse(null, { status: 401 })));
    expect(await store.login('x@test.com', 'bad')).toBe('invalid-credentials');
    server.use(http.post(`${API}/api/auth/login`, () => new HttpResponse(null, { status: 429 })));
    expect(await store.login('x@test.com', 'bad')).toBe('too-many-attempts');
  });

  it('shares a single refresh request between concurrent callers', async () => {
    let calls = 0;
    server.use(
      http.post(`${API}/api/auth/refresh`, async () => {
        calls++;
        await new Promise((r) => setTimeout(r, 10));
        return HttpResponse.json(session({ accessToken: 'access-2' }));
      }),
    );
    const store = setup();
    const results = await Promise.all([store.refresh(), store.refresh(), store.refresh()]);
    expect(results).toEqual([true, true, true]);
    expect(calls).toBe(1);
    expect(store.accessToken()).toBe('access-2');
  });

  it('clears the session when the refresh is rejected', async () => {
    server.use(http.post(`${API}/api/auth/refresh`, () => new HttpResponse(null, { status: 401 })));
    const store = setup();
    await store.login('admin@test.com', 'pw');
    expect(await store.refresh()).toBe(false);
    expect(store.isAuthenticated()).toBe(false);
    expect(store.context()).toBeNull();
  });

  it('on 401 renews once and repeats the request with the new token', async () => {
    const seen: (string | null)[] = [];
    server.use(
      http.get(`${API}/api/me/context`, ({ request }) => {
        const auth = request.headers.get('authorization');
        seen.push(auth);
        return auth === 'Bearer access-2'
          ? HttpResponse.json(context())
          : new HttpResponse(null, { status: 401 });
      }),
    );
    const store = setup();
    await store.login('admin@test.com', 'pw');
    expect(seen).toEqual(['Bearer access-1', 'Bearer access-2']);
    expect(store.context()).not.toBeNull();
  });

  it('native: sends X-Client and keeps the refresh token from the body', async () => {
    let header: string | null = null;
    let body: unknown = null;
    server.use(
      http.post(`${API}/api/auth/login`, ({ request }) => {
        header = request.headers.get('x-client');
        return HttpResponse.json(session({ refreshToken: 'rt-1' }));
      }),
      http.post(`${API}/api/auth/refresh`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json(session({ accessToken: 'access-2', refreshToken: 'rt-2' }));
      }),
    );
    const store = setup(true);
    await store.login('admin@test.com', 'pw');
    expect(header).toBe('native');
    await store.refresh();
    expect(body).toEqual({ refreshToken: 'rt-1' });
  });
});

describe('guards', () => {
  const run = <T>(fn: () => T): T => TestBed.runInInjectionContext(fn);
  const url = (tree: unknown) => TestBed.inject(Router).serializeUrl(tree as UrlTree);

  it('authGuard sends anonymous users to login with returnUrl', () => {
    setup();
    const result = run(() => authGuard({} as never, { url: '/app/unidades' } as never));
    expect(url(result)).toBe('/entrar?returnUrl=%2Fapp%2Funidades');
  });

  it('orgGuard sends multi-org users without org to the picker', async () => {
    server.use(
      http.post(`${API}/api/auth/login`, () =>
        HttpResponse.json(
          session({
            organizationId: null,
            organizations: [
              { id: 'a', name: 'A', slug: 'a' },
              { id: 'b', name: 'B', slug: 'b' },
            ],
          }),
        ),
      ),
    );
    const store = setup();
    await store.login('multiorg@test.com', 'pw');
    const result = await run(() => orgGuard({} as never, {} as never));
    expect(url(result)).toBe('/organizacao');
  });

  it('permissionGuard blocks a destination without the permission', async () => {
    server.use(
      http.get(`${API}/api/me/context`, () =>
        HttpResponse.json(context({ roles: ['secretary'], permissions: [] })),
      ),
    );
    const store = setup();
    await store.login('secretaria@test.com', 'pw');
    const result = run(() =>
      permissionGuard({ data: { destination: 'unidades' } } as never, {} as never),
    );
    expect(url(result)).toBe('/app/sem-permissao');
    expect(
      run(() => permissionGuard({ data: { destination: 'servicos' } } as never, {} as never)),
    ).toBe(true);
  });

  it('platformGuard lets only a platform account in; the home of the super admin is the Painel', async () => {
    const platform = context({
      accountKind: 'platform',
      organization: null,
      activeUnit: null,
      units: [],
      roles: [],
      permissions: [],
    });
    server.use(http.get(`${API}/api/me/context`, () => HttpResponse.json(platform)));
    const store = setup();
    await store.login('superadmin@test.com', 'pw');
    expect(run(() => platformGuard({} as never, {} as never))).toBe(true);
    expect(url(run(() => homeRedirectGuard({} as never, {} as never)))).toBe('/app/plataforma');

    server.use(http.get(`${API}/api/me/context`, () => HttpResponse.json(context())));
    await store.loadContext();
    expect(url(run(() => platformGuard({} as never, {} as never)))).toBe('/app/sem-permissao');
  });

  it('homeRedirectGuard sends a patient account to Agendar, not a 403', async () => {
    server.use(
      http.get(`${API}/api/me/context`, () =>
        HttpResponse.json(
          context({
            accountKind: 'patient',
            organization: null,
            activeUnit: null,
            units: [],
            roles: [],
            permissions: [],
          }),
        ),
      ),
    );
    const store = setup();
    await store.login('paciente@test.com', 'pw');
    expect(url(run(() => homeRedirectGuard({} as never, {} as never)))).toBe('/app/agendar');
  });
});
