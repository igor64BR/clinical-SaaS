import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { SessionStore } from '../../core/session/session.store';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { API, patient } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { PatientDetailPage } from '../patients/patient-detail.page';
import { ConfirmAccountLinkPage } from './confirm-account-link.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const session = {
  selectOrganization: vi.fn(async () => true),
  permissions: signal(new Set(['privacy-requests.manage'])),
  context: () => null,
};
const router = { navigate: vi.fn(async () => true) };
const confirmDialog = { confirm: vi.fn(async () => true) };

function setup(): void {
  vi.clearAllMocks();
  TestBed.configureTestingModule({
    imports: [
      TranslocoTestingModule.forRoot({
        langs: { 'pt-BR': {} },
        translocoConfig: { defaultLang: 'pt-BR' },
      }),
    ],
    providers: [
      { provide: SessionStore, useValue: session },
      { provide: Router, useValue: router },
      { provide: ConfirmDialogService, useValue: confirmDialog },
    ],
  });
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
}

function confirmPage(token: string | undefined): ConfirmAccountLinkPage {
  setup();
  const fixture = TestBed.createComponent(ConfirmAccountLinkPage);
  fixture.componentRef.setInput('token', token);
  return fixture.componentInstance;
}

describe('ConfirmAccountLinkPage', () => {
  it('confirms only on click, then enters the new organization', async () => {
    let body: unknown = null;
    server.use(
      http.post(`${API}/api/me/account-link/confirm`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json({ patientId: 'p-1', organizationId: 'org-9' });
      }),
    );
    const page = confirmPage('tok-1');
    expect(body).toBeNull();
    await page.confirm();
    expect(body).toEqual({ token: 'tok-1' });
    expect(session.selectOrganization).toHaveBeenCalledWith('org-9');
    expect(router.navigate).toHaveBeenCalledWith(['/app']);
  });

  it('tells an invalid, expired, used or foreign token apart from a transient failure', async () => {
    server.use(
      http.post(
        `${API}/api/me/account-link/confirm`,
        () => new HttpResponse(null, { status: 404 }),
      ),
    );
    const page = confirmPage('tok-x');
    await page.confirm();
    expect(page.state()).toBe('invalid');
    expect(session.selectOrganization).not.toHaveBeenCalled();

    server.use(
      http.post(
        `${API}/api/me/account-link/confirm`,
        () => new HttpResponse(null, { status: 500 }),
      ),
    );
    await page.confirm();
    expect(page.state()).toBe('failed');
  });

  it('does nothing without a token', async () => {
    const page = confirmPage(undefined);
    await page.confirm();
    expect(page.state()).toBe('idle');
  });
});

describe('PatientDetailPage account link', () => {
  function detail(): PatientDetailPage {
    setup();
    return TestBed.runInInjectionContext(() => new PatientDetailPage());
  }

  it('invites the account by the record e-mail and shows the pending state', async () => {
    let body: unknown = null;
    server.use(
      http.post(`${API}/api/patients/p-1/account-link`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json({
          patientId: 'p-1',
          status: 'pending',
          expiresAt: '2026-12-28T12:00:00Z',
        });
      }),
    );
    const page = detail();
    await page.inviteAccount(patient({ email: 'ana@exemplo.com' }));
    expect(body).toEqual({ email: 'ana@exemplo.com' });
    expect(page.link()?.status).toBe('pending');
    expect(page.message()).toBe('patients.account.invited');
  });

  it('explains 404 (no verified account) and 409 (other account) on invite', async () => {
    const page = detail();
    server.use(
      http.post(
        `${API}/api/patients/p-1/account-link`,
        () => new HttpResponse(null, { status: 404 }),
      ),
    );
    await page.inviteAccount(patient({ email: 'ana@exemplo.com' }));
    expect(page.message()).toBe('patients.account.noAccount');
    server.use(
      http.post(
        `${API}/api/patients/p-1/account-link`,
        () => new HttpResponse(null, { status: 409 }),
      ),
    );
    await page.inviteAccount(patient({ email: 'ana@exemplo.com' }));
    expect(page.message()).toBe('patients.account.conflict');
  });

  it('unlinks only after confirmation and falls back to no link', async () => {
    let calls = 0;
    server.use(
      http.delete(`${API}/api/patients/p-1/account-link`, () => {
        calls++;
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const page = detail();
    confirmDialog.confirm.mockResolvedValueOnce(false);
    await page.unlinkAccount(patient());
    expect(calls).toBe(0);
    await page.unlinkAccount(patient());
    expect(calls).toBe(1);
    expect(page.link()?.status).toBe('none');
    expect(page.message()).toBe('patients.account.unlinked');
  });
});
