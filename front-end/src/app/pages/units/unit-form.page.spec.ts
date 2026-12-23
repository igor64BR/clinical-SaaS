import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ToastController } from '@ionic/angular/toast-controller';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import type {
  HttpValidationProblemDetails,
  PostApiUnitsResponse,
  UnitRequest,
} from '../../api/generated/types.gen';
import { API, unit } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { createSessionFetch } from '../../core/session/api-client';
import { SessionStore } from '../../core/session/session.store';
import { UnitFormPage } from './unit-form.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function create(): UnitFormPage {
  TestBed.configureTestingModule({
    imports: [
      TranslocoTestingModule.forRoot({
        langs: { 'pt-BR': {} },
        translocoConfig: { defaultLang: 'pt-BR' },
      }),
    ],
    providers: [
      provideRouter([{ path: 'app/unidades', children: [] }]),
      {
        provide: ToastController,
        useValue: { create: async () => ({ present: async () => undefined }) },
      },
    ],
  });
  client.setConfig({
    baseUrl: API,
    fetch: createSessionFetch(TestBed.inject(SessionStore), (...a) => globalThis.fetch(...a)),
  });
  return TestBed.runInInjectionContext(() => new UnitFormPage());
}

function fill(page: UnitFormPage): void {
  page.form.setValue({
    name: ' Centro ',
    cep: '01001-000',
    street: 'Praca da Se',
    number: '1',
    complement: '',
    district: 'Se',
    city: 'Sao Paulo',
    state: 'SP',
    phone: '',
    whatsApp: '+5511999990000',
    timeZone: 'America/Sao_Paulo',
  });
}

describe('UnitFormPage', () => {
  it('does not call the API while the form is invalid', async () => {
    let called = false;
    server.use(http.post(`${API}/api/units`, () => ((called = true), HttpResponse.json(unit()))));
    const page = create();
    await page.save();
    expect(called).toBe(false);
    expect(page.form.controls.name.touched).toBe(true);
  });

  it('creates the unit with trimmed values and nulls for empty optionals, then goes back to the list', async () => {
    let body: UnitRequest | null = null;
    server.use(
      http.post<never, UnitRequest, PostApiUnitsResponse>(
        `${API}/api/units`,
        async ({ request }) => {
          body = await request.json();
          return HttpResponse.json(unit({ id: 'unit-3' }), { status: 201 });
        },
      ),
    );
    const page = create();
    fill(page);
    await page.save();
    expect(body).toMatchObject({
      name: 'Centro',
      complement: null,
      phone: null,
      whatsApp: '+5511999990000',
      specialty: 'dentistry',
    });
    expect(TestBed.inject(Router).url).toBe('/app/unidades');
  });

  it('maps ProblemDetails errors onto the matching fields', async () => {
    server.use(
      http.post<never, never, HttpValidationProblemDetails>(`${API}/api/units`, () =>
        HttpResponse.json({ status: 400, errors: { cep: ['invalid'] } }, { status: 400 }),
      ),
    );
    const page = create();
    fill(page);
    await page.save();
    expect(page.form.controls.cep.errors?.['server']).toBe('invalid');
    expect(page.errorKey('cep')).toBe('units.errors.cep');
    expect(page.failed()).toBe(false);
  });

  it('shows a generic failure when the error has no field', async () => {
    server.use(http.post(`${API}/api/units`, () => new HttpResponse(null, { status: 500 })));
    const page = create();
    fill(page);
    await page.save();
    expect(page.failed()).toBe(true);
  });

  describe('tabs', () => {
    const flagged = (page: UnitFormPage) =>
      page
        .tabItems()
        .filter((t) => t.invalid)
        .map((t) => t.id);

    it('groups fields in unit, address and contact tabs', () => {
      expect(
        create()
          .tabItems()
          .map((t) => t.id),
      ).toEqual(['unit', 'address', 'contact']);
    });

    it('opens the tab of the first invalid field and flags every tab with errors', async () => {
      const page = create();
      fill(page);
      page.form.patchValue({ whatsApp: 'abc' });
      page.activeTab.set('unit');
      await page.save();
      expect(page.activeTab()).toBe('contact');
      expect(flagged(page)).toEqual(['contact']);

      page.form.patchValue({ name: '', city: '' });
      await page.save();
      expect(page.activeTab()).toBe('unit');
      expect(flagged(page)).toEqual(['unit', 'address', 'contact']);
    });

    it('reveals the tab of a field flagged by the server', async () => {
      server.use(
        http.post<never, never, HttpValidationProblemDetails>(`${API}/api/units`, () =>
          HttpResponse.json({ status: 400, errors: { cep: ['invalid'] } }, { status: 400 }),
        ),
      );
      const page = create();
      fill(page);
      page.activeTab.set('unit');
      await page.save();
      expect(page.activeTab()).toBe('address');
      expect(flagged(page)).toEqual(['address']);
    });
  });
});
