import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import type { CreateOrganizationRequest } from '../../api/generated/types.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { orgItem } from '../../../testing/msw/platform';
import { translocoTesting } from '../../i18n/testing';
import { OrganizationFormPage } from './organization-form.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function create(): OrganizationFormPage {
  TestBed.configureTestingModule({ imports: [translocoTesting()], providers: [provideRouter([])] });
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.runInInjectionContext(() => new OrganizationFormPage());
}

function fill(page: OrganizationFormPage, overrides = {}): void {
  page.form.patchValue({
    legalName: ' Sorriso Vivo Odontologia LTDA ',
    name: '',
    cnpj: '11.222.333/0001-81',
    slug: 'sorriso-vivo',
    adminEmail: 'marina@sorrisovivo.test',
    ...overrides,
  });
}

const created = {
  id: 'org-9',
  name: 'Sorriso Vivo Odontologia LTDA',
  legalName: 'Sorriso Vivo Odontologia LTDA',
  cnpj: '11222333000181',
  slug: 'sorriso-vivo',
  status: 'active',
  adminEmail: 'marina@sorrisovivo.test',
  inviteExpiresAt: '2026-03-13T15:30:00Z',
};

describe('OrganizationFormPage', () => {
  it('suggests the slug from the name until the user edits it', () => {
    const page = create();
    page.form.controls.name.setValue('Clínica Sorriso Vivo');
    expect(page.form.controls.slug.value).toBe('clinica-sorriso-vivo');
    page.slugEdited = true;
    page.form.controls.name.setValue('Outro nome');
    expect(page.form.controls.slug.value).toBe('clinica-sorriso-vivo');
  });

  it('falls back to the legal name for the slug when the trade name is empty', () => {
    const page = create();
    page.form.controls.legalName.setValue('Odonto Vida LTDA');
    expect(page.form.controls.slug.value).toBe('odonto-vida-ltda');
  });

  it('does not call the API with an invalid CNPJ check digit', async () => {
    let called = false;
    server.use(
      http.post(
        `${API}/api/platform/organizations`,
        () => ((called = true), HttpResponse.json({})),
      ),
    );
    const page = create();
    fill(page, { cnpj: '11.222.333/0001-82' });
    await page.save();
    expect(called).toBe(false);
    expect(page.invalid('cnpj')).toBe(true);
    expect(page.errorKey('cnpj')).toBe('platform.newOrg.errors.cnpj');
  });

  it('sends trimmed values and null for an empty trade name, then shows the invite', async () => {
    let body: CreateOrganizationRequest | null = null;
    server.use(
      http.post(`${API}/api/platform/organizations`, async ({ request }) => {
        body = (await request.json()) as CreateOrganizationRequest;
        return HttpResponse.json(created, { status: 201 });
      }),
    );
    const page = create();
    fill(page);
    await page.save();
    expect(body).toEqual({
      legalName: 'Sorriso Vivo Odontologia LTDA',
      name: null,
      cnpj: '11.222.333/0001-81',
      slug: 'sorriso-vivo',
      adminEmail: 'marina@sorrisovivo.test',
    });
    expect(page.created()?.adminEmail).toBe('marina@sorrisovivo.test');
    expect(page.expiresAt()).toBe('13/03/2026 12:30');
  });

  it('shows "slug in use" on the slug field and keeps the form filled on 409', async () => {
    server.use(
      http.post(`${API}/api/platform/organizations`, () =>
        HttpResponse.json({ title: 'CNPJ or slug already in use' }, { status: 409 }),
      ),
      http.get(`${API}/api/platform/organizations`, () =>
        HttpResponse.json({ items: [], page: 1, pageSize: 20, total: 0 }),
      ),
    );
    const page = create();
    fill(page);
    await page.save();
    expect(page.errorKey('slug')).toBe('platform.newOrg.errors.slugInUse');
    expect(page.invalid('slug')).toBe(true);
    expect(page.invalid('cnpj')).toBe(false);
    expect(page.form.controls.legalName.value).toContain('Sorriso Vivo');
    expect(page.created()).toBeNull();
  });

  it('blames the CNPJ when an organization with that CNPJ exists', async () => {
    server.use(
      http.post(`${API}/api/platform/organizations`, () => new HttpResponse(null, { status: 409 })),
      http.get(`${API}/api/platform/organizations`, ({ request }) => {
        expect(new URL(request.url).searchParams.get('search')).toBe('11222333000181');
        return HttpResponse.json({
          items: [orgItem({ cnpj: '11222333000181' })],
          page: 1,
          pageSize: 20,
          total: 1,
        });
      }),
    );
    const page = create();
    fill(page);
    await page.save();
    expect(page.errorKey('cnpj')).toBe('platform.newOrg.errors.cnpjInUse');
    expect(page.invalid('slug')).toBe(false);
  });

  it('shows a generic failure when the server breaks', async () => {
    server.use(http.post(`${API}/api/platform/organizations`, () => HttpResponse.error()));
    const page = create();
    fill(page);
    await page.save();
    expect(page.failed()).toBe(true);
    expect(page.busy()).toBe(false);
  });
});
