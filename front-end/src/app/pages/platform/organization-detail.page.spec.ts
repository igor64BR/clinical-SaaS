import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ToastController } from '@ionic/angular/toast-controller';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { orgItem } from '../../../testing/msw/platform';
import { translocoTesting } from '../../i18n/testing';
import { OrganizationDetailPage } from './organization-detail.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const toast = vi.fn(async () => ({ present: async () => undefined }));

function create(): OrganizationDetailPage {
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [provideRouter([]), { provide: ToastController, useValue: { create: toast } }],
  });
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  const fixture = TestBed.createComponent(OrganizationDetailPage);
  fixture.componentRef.setInput('id', 'org-1');
  return fixture.componentInstance;
}

function state(status: 'active' | 'suspended') {
  let current = status;
  server.use(
    http.get(`${API}/api/platform/organizations/org-1`, () =>
      HttpResponse.json(
        orgItem({
          status: current,
          suspendedAt: current === 'suspended' ? '2026-03-10T15:30:00Z' : null,
        }),
      ),
    ),
    http.post(`${API}/api/platform/organizations/org-1/suspend`, () => {
      current = 'suspended';
      return new HttpResponse(null, { status: 204 });
    }),
    http.post(`${API}/api/platform/organizations/org-1/reactivate`, () => {
      current = 'active';
      return new HttpResponse(null, { status: 204 });
    }),
  );
}

describe('OrganizationDetailPage', () => {
  it('shows registry facts and the counts, with the CNPJ masked', async () => {
    state('active');
    const page = create();
    await page.load();
    const facts = Object.fromEntries(page.facts().map((f) => [f.key, f.value]));
    expect(facts['cnpj']).toBe('11.222.333/0001-81');
    expect(facts['units']).toBe('2');
    expect(facts['users']).toBe('7');
    expect(facts['suspendedAt']).toBeUndefined();
  });

  it('suspends with the reason, reloads as suspended and shows the date for the banner', async () => {
    state('active');
    const page = create();
    await page.load();
    page.openDialog('suspend');
    expect(page.dialog()).toBe('suspend');
    await page.confirm('suspend', 'Inadimplência há 60 dias');
    expect(page.dialog()).toBeNull();
    expect(page.org()?.status).toBe('suspended');
    expect(page.suspendedAt()).toBe('10/03/2026 12:30');
    expect(toast).toHaveBeenCalled();
  });

  it('reactivates a suspended organization', async () => {
    state('suspended');
    const page = create();
    await page.load();
    await page.confirm('reactivate', 'Pagamento regularizado');
    expect(page.org()?.status).toBe('active');
    expect(page.facts().some((f) => f.key === 'suspendedAt')).toBe(false);
  });

  it('keeps the dialog open with a stale-status message on 409 and refreshes the data', async () => {
    state('active');
    const page = create();
    await page.load();
    page.openDialog('suspend');
    server.use(
      http.post(`${API}/api/platform/organizations/org-1/suspend`, () => {
        return HttpResponse.json(
          { title: 'Organization is not in the expected status' },
          { status: 409 },
        );
      }),
      http.get(`${API}/api/platform/organizations/org-1`, () =>
        HttpResponse.json(orgItem({ status: 'suspended', suspendedAt: '2026-03-10T15:30:00Z' })),
      ),
    );
    await page.confirm('suspend', 'Inadimplência há 60 dias');
    expect(page.dialogError()).toBe('stale');
    expect(page.org()?.status).toBe('suspended');
  });

  it('keeps the dialog on a network failure so the user can retry', async () => {
    state('active');
    const page = create();
    await page.load();
    page.openDialog('suspend');
    server.use(
      http.post(`${API}/api/platform/organizations/org-1/suspend`, () => HttpResponse.error()),
    );
    await page.confirm('suspend', 'Inadimplência há 60 dias');
    expect(page.dialog()).toBe('suspend');
    expect(page.dialogError()).toBe('failed');
  });

  it('distinguishes not found from a load failure and sends 403 to the forbidden page', async () => {
    const page = create();
    server.use(
      http.get(
        `${API}/api/platform/organizations/org-1`,
        () => new HttpResponse(null, { status: 404 }),
      ),
    );
    await page.load();
    expect(page.notFound()).toBe(true);
    expect(page.failed()).toBe(false);

    server.use(http.get(`${API}/api/platform/organizations/org-1`, () => HttpResponse.error()));
    await page.load();
    expect(page.failed()).toBe(true);

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    server.use(
      http.get(
        `${API}/api/platform/organizations/org-1`,
        () => new HttpResponse(null, { status: 403 }),
      ),
    );
    await page.load();
    expect(navigate).toHaveBeenCalledWith(['/app/sem-permissao']);
  });

  it('never renders identified clinical fields even if the payload carries them', async () => {
    server.use(
      http.get(`${API}/api/platform/organizations/org-1`, () =>
        HttpResponse.json({
          ...orgItem({ status: 'active' }),
          ...{
            patientName: 'Maria Paciente Sigilosa',
            cpf: '123.456.789-09',
            medicalRecord: 'PRONTUARIO-XYZ',
            diagnosis: 'CID-SIGILO',
          },
        }),
      ),
    );
    const page = create();
    const fixture = TestBed.createComponent(OrganizationDetailPage);
    fixture.componentRef.setInput('id', 'org-1');
    await fixture.componentInstance.load();
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text.length).toBeGreaterThan(0);
    for (const v of ['Maria Paciente Sigilosa', '123.456.789-09', 'PRONTUARIO-XYZ', 'CID-SIGILO']) {
      expect(text).not.toContain(v);
    }
    expect(JSON.stringify(fixture.componentInstance.org())).not.toContain('123.456.789-09');
    expect(page).toBeTruthy();
  });

  it('starts in loading state with no data and no error', () => {
    state('active');
    const page = create();
    expect(page.org()).toBeNull();
    expect(page.failed()).toBe(false);
    expect(page.notFound()).toBe(false);
  });
});
