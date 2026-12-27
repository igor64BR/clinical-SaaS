import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { AcceptInvitationPage } from './accept-invitation.page';
import { SessionStore } from '../../core/session/session.store';
import { AuthFlowsService } from './auth.service';
import { ForgotPasswordPage } from './forgot-password.page';
import { ResetPasswordPage } from './reset-password.page';

const fail = (status: number, errors: Record<string, string[]> = {}) => ({
  ok: false as const,
  status,
  errors,
});

function fakeSession(email: string | null = null) {
  const authenticated = signal(email !== null);
  const context = signal(email ? { user: { id: 'u', name: 'Ana', email } } : null);
  return {
    isAuthenticated: authenticated.asReadonly(),
    context: context.asReadonly(),
    restore: vi.fn(async () => false),
    logout: vi.fn(async () => {
      authenticated.set(false);
      context.set(null);
    }),
  };
}

function setup(
  auth: Partial<AuthFlowsService>,
  token: string | null = 'tok',
  session = fakeSession(),
): void {
  TestBed.configureTestingModule({
    providers: [
      { provide: AuthFlowsService, useValue: auth },
      { provide: SessionStore, useValue: session },
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { queryParamMap: convertToParamMap(token ? { token } : {}) } },
      },
    ],
  });
}

const build = <T>(type: new () => T): T => TestBed.runInInjectionContext(() => new type());

describe('ForgotPasswordPage', () => {
  it('shows the same neutral message whatever the e-mail', async () => {
    const forgot = vi.fn(async () => ({ ok: true as const, data: null }));
    setup({ forgot });
    const page = build(ForgotPasswordPage);
    page.form.setValue({ email: 'x@test.com' });
    await page.submit();
    expect(forgot).toHaveBeenCalledWith('x@test.com');
    expect(page.sent()).toBe(true);
  });

  it('asks to wait on 429 and does not call the API with an invalid e-mail', async () => {
    const forgot = vi.fn(async () => fail(429));
    setup({ forgot });
    const page = build(ForgotPasswordPage);
    await page.submit();
    expect(forgot).not.toHaveBeenCalled();
    page.form.setValue({ email: 'x@test.com' });
    await page.submit();
    expect(page.sent()).toBe(false);
    expect(page.errorKey()).toBe('auth.errors.tooMany');
  });
});

describe('ResetPasswordPage', () => {
  const fill = (page: ResetPasswordPage, password = 'uma senha longa', confirm = password) =>
    page.form.setValue({ password, confirm });

  it('starts invalid without a token', () => {
    setup({}, null);
    expect(build(ResetPasswordPage).state()).toBe('invalid');
  });

  it('blocks short or mismatched passwords before the API', async () => {
    const reset = vi.fn();
    setup({ reset });
    const page = build(ResetPasswordPage);
    fill(page, 'curta');
    await page.submit();
    expect(page.passwordError()).toBe('auth.errors.passwordShort');
    fill(page, 'uma senha longa', 'outra senha longa');
    await page.submit();
    expect(page.mismatch()).toBe(true);
    expect(reset).not.toHaveBeenCalled();
  });

  it('finishes on 204 and clears the password', async () => {
    const reset = vi.fn(async () => ({ ok: true as const, data: undefined }));
    setup({ reset });
    const page = build(ResetPasswordPage);
    fill(page);
    await page.submit();
    expect(reset).toHaveBeenCalledWith('tok', 'uma senha longa');
    expect(page.state()).toBe('done');
    expect(page.form.controls.password.value).toBe('');
  });

  it('maps a generic 400 to an invalid link and a newPassword 400 to a weak password', async () => {
    const reset = vi.fn(async () => fail(400));
    setup({ reset });
    const page = build(ResetPasswordPage);
    fill(page);
    await page.submit();
    expect(page.state()).toBe('invalid');

    reset.mockResolvedValueOnce(fail(400, { newPassword: ['weak'] }));
    const other = build(ResetPasswordPage);
    fill(other);
    await other.submit();
    expect(other.state()).toBe('form');
    expect(other.passwordError()).toBe('auth.errors.weak');
  });
});

describe('AcceptInvitationPage', () => {
  const preview = (accountExists: boolean) =>
    vi.fn(async () => ({
      ok: true as const,
      data: {
        organizationName: 'Clínica',
        unitName: 'Centro',
        role: 'secretary',
        maskedEmail: 'j***@example.com',
        accountExists,
      },
    }));

  it('shows an invalid invitation on 404', async () => {
    setup({ preview: vi.fn(async () => fail(404)) });
    const page = build(AcceptInvitationPage);
    await page.load();
    expect(page.state()).toBe('invalid');
  });

  it('creates the account with name and password when there is none', async () => {
    const accept = vi.fn(async () => ({ ok: true as const, data: { accountCreated: true } }));
    setup({ preview: preview(false), accept });
    const page = build(AcceptInvitationPage);
    await page.load();
    page.form.setValue({
      name: ' Joana ',
      password: 'uma senha longa',
      confirm: 'uma senha longa',
    });
    await page.submit();
    expect(accept).toHaveBeenCalledWith('tok', 'Joana', 'uma senha longa');
    expect(page.state()).toBe('done');
    expect(page.created()).toBe(true);
  });

  it('only confirms when the account exists', async () => {
    const accept = vi.fn(async () => ({ ok: true as const, data: { accountCreated: false } }));
    setup({ preview: preview(true), accept });
    const page = build(AcceptInvitationPage);
    await page.load();
    await page.submit();
    expect(accept).toHaveBeenCalledWith('tok', null, null);
    expect(page.created()).toBe(false);
  });

  it('explains the patient-account conflict', async () => {
    const accept = vi.fn(async () => ({ ...fail(409), patientAccount: true }));
    setup({ preview: preview(true), accept });
    const page = build(AcceptInvitationPage);
    await page.load();
    await page.submit();
    expect(page.state()).toBe('patient');
  });

  it('warns about an active session and signs out on request', async () => {
    const session = fakeSession('ana@test.com');
    setup({ preview: preview(true) }, 'tok', session);
    const page = build(AcceptInvitationPage);
    await page.load();
    expect(session.restore).not.toHaveBeenCalled();
    expect(page.signedIn()).toBe(true);
    expect(page.signedInEmail()).toBe('ana@test.com');
    await page.signOut();
    expect(session.logout).toHaveBeenCalled();
    expect(page.signedIn()).toBe(false);
    expect(page.state()).toBe('ready');
  });

  it('tries to restore a session before showing the invitation', async () => {
    const session = fakeSession();
    setup({ preview: preview(false) }, 'tok', session);
    const page = build(AcceptInvitationPage);
    await page.load();
    expect(session.restore).toHaveBeenCalled();
    expect(page.signedIn()).toBe(false);
  });
});
