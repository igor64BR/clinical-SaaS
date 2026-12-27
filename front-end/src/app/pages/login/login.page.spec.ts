import { TestBed } from '@angular/core/testing';
import { NavController } from '@ionic/angular/nav-controller';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { OrganizationPickerPage } from '../organization/organization-picker.page';
import type { LoginOutcome } from '../../core/session/session.store';
import { SessionStore } from '../../core/session/session.store';
import { LoginPage } from './login.page';

function setup(
  session: Partial<SessionStore>,
  returnUrl: string | null = null,
  nav: Partial<NavController> = {},
): Router {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: 'app', children: [{ path: '**', children: [] }] },
        { path: 'organizacao', children: [] },
        { path: 'entrar', children: [] },
      ]),
      { provide: SessionStore, useValue: session },
      { provide: NavController, useValue: nav },
      {
        provide: ActivatedRoute,
        useValue: {
          snapshot: { queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}) },
        },
      },
    ],
  });
  return TestBed.inject(Router);
}

const login = (outcome: LoginOutcome) => vi.fn(async () => outcome);

function page(): LoginPage {
  const p = TestBed.runInInjectionContext(() => new LoginPage());
  p.form.setValue({ email: 'admin@test.com', password: 'pw' });
  return p;
}

describe('LoginPage', () => {
  it('signs in and honours returnUrl', async () => {
    const fn = login('signed-in');
    const router = setup({ login: fn }, '/app/unidades');
    await page().submit();
    expect(fn).toHaveBeenCalledWith('admin@test.com', 'pw');
    expect(router.url).toBe('/app/unidades');
  });

  it('lands on the new appointment after login from the public page', async () => {
    const router = setup({ login: login('signed-in') }, '/app/agendar');
    await page().submit();
    expect(router.url).toBe('/app/agendar');
  });

  it.each(['https://evil.com/x', '//evil.com', 'javascript:alert(1)'])(
    'ignores an external returnUrl (%s)',
    async (returnUrl) => {
      const router = setup({ login: login('signed-in') }, returnUrl);
      await page().submit();
      expect(router.url).toBe('/app');
    },
  );

  it('keeps the returnUrl through the organization picker', async () => {
    const router = setup({ login: login('choose-organization') }, '/app/agendar');
    await page().submit();
    expect(router.url).toBe('/organizacao?returnUrl=%2Fapp%2Fagendar');
  });

  it('sends multi-org users to the organization picker', async () => {
    const router = setup({ login: login('choose-organization') });
    await page().submit();
    expect(router.url).toBe('/organizacao');
  });

  it('shows a generic credentials error and clears only the password', async () => {
    setup({ login: login('invalid-credentials') });
    const p = page();
    await p.submit();
    expect(p.errorKey()).toBe('login.errors.invalid');
    expect(p.form.controls.password.value).toBe('');
    expect(p.form.controls.email.value).toBe('admin@test.com');
  });

  it.each<LoginOutcome>(['signed-in', 'choose-organization'])(
    'clears the password once the sign-in succeeds (%s)',
    async (outcome) => {
      setup({ login: login(outcome) });
      const p = page();
      await p.submit();
      expect(p.form.controls.password.value).toBe('');
    },
  );

  it('does not call the server with an invalid form', async () => {
    const fn = login('signed-in');
    setup({ login: fn });
    const p = TestBed.runInInjectionContext(() => new LoginPage());
    await p.submit();
    expect(fn).not.toHaveBeenCalled();
  });
});

describe('OrganizationPickerPage', () => {
  it('enters the app after choosing an organization', async () => {
    const router = setup({ selectOrganization: vi.fn(async () => true) });
    const p = TestBed.runInInjectionContext(() => new OrganizationPickerPage());
    await p.choose('org-2');
    expect(router.url).toBe('/app');
  });

  it('honours an internal returnUrl after choosing an organization', async () => {
    const router = setup({ selectOrganization: vi.fn(async () => true) }, '/app/agendar');
    const p = TestBed.runInInjectionContext(() => new OrganizationPickerPage());
    await p.choose('org-2');
    expect(router.url).toBe('/app/agendar');
  });

  it('ignores an external returnUrl after choosing an organization', async () => {
    const router = setup({ selectOrganization: vi.fn(async () => true) }, '//evil.com');
    const p = TestBed.runInInjectionContext(() => new OrganizationPickerPage());
    await p.choose('org-2');
    expect(router.url).toBe('/app');
  });

  it('signs out back to a fresh login page, dropping the cached page stack', async () => {
    const navigateRoot = vi.fn(async () => true);
    const logout = vi.fn(async () => undefined);
    setup({ logout }, null, { navigateRoot });
    const p = TestBed.runInInjectionContext(() => new OrganizationPickerPage());
    await p.signOut();
    expect(logout).toHaveBeenCalled();
    expect(navigateRoot).toHaveBeenCalledWith('/entrar', { animated: false });
  });

  it('keeps the picker and flags the failure when selection fails', async () => {
    setup({ selectOrganization: vi.fn(async () => false) });
    const p = TestBed.runInInjectionContext(() => new OrganizationPickerPage());
    await p.choose('org-2');
    expect(p.failed()).toBe(true);
  });
});
