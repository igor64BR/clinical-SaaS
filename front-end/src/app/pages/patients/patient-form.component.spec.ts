import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import type { PatientRequest } from '../../api/generated/types.gen';
import { API, patient } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { PatientFormComponent } from './patient-form.component';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function create(existing: ReturnType<typeof patient> | null = null) {
  TestBed.configureTestingModule({
    imports: [
      TranslocoTestingModule.forRoot({
        langs: { 'pt-BR': {} },
        translocoConfig: { defaultLang: 'pt-BR' },
      }),
    ],
  });
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  const fixture = TestBed.createComponent(PatientFormComponent);
  fixture.componentRef.setInput('patient', existing);
  fixture.detectChanges();
  return Object.assign(fixture.componentInstance, { fixture });
}

const adult = {
  fullName: ' Ana Lima ',
  socialName: '',
  cpf: '529.982.247-25',
  birthDate: '1990-01-02',
  mobile: '(11) 91234-5678',
};

function yearsAgo(years: number): string {
  const d = new Date();
  d.setFullYear(d.getFullYear() - years);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

describe('PatientFormComponent', () => {
  it('does not call the API while invalid', async () => {
    let called = false;
    server.use(http.post(`${API}/api/patients`, () => ((called = true), HttpResponse.json({}))));
    const form = create();
    await form.save();
    expect(called).toBe(false);
    expect(form.form.controls.fullName.touched).toBe(true);
  });

  it('sends digits-only CPF, trimmed name and null address and guardian for an adult', async () => {
    let body: PatientRequest | null = null;
    server.use(
      http.post<never, PatientRequest>(`${API}/api/patients`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json(patient(), { status: 201 });
      }),
    );
    const form = create();
    form.form.patchValue(adult);
    await form.save();
    expect(body).toMatchObject({
      fullName: 'Ana Lima',
      cpf: '52998224725',
      socialName: null,
      address: null,
      guardianPatientId: null,
    });
  });

  it('blocks saving a minor without a guardian and sends the chosen one', async () => {
    let body: PatientRequest | null = null;
    server.use(
      http.post<never, PatientRequest>(`${API}/api/patients`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json(patient(), { status: 201 });
      }),
    );
    const form = create();
    form.form.patchValue({ ...adult, birthDate: yearsAgo(10) });
    await form.save();
    expect(form.guardianError()).toBe(true);
    expect(body).toBeNull();

    form.guardian.set({ id: 'g-1', fullName: 'Pai', socialName: null, birthDate: '1980-01-01' });
    await form.save();
    expect(body).toMatchObject({ guardianPatientId: 'g-1' });
  });

  it('puts a 409 on the CPF field without echoing the number and keeps the other fields', async () => {
    server.use(
      http.post(`${API}/api/patients`, () => HttpResponse.json({ title: 'dup' }, { status: 409 })),
    );
    const form = create();
    form.form.patchValue(adult);
    await form.save();
    const cpf = form.form.controls.cpf;
    expect(cpf.errors?.['server']).toBe(true);
    expect(form.errorKey('cpf')).toBe('patients.errors.cpf');
    expect(form.form.controls.fullName.value).toBe(' Ana Lima ');
    expect(form.failed()).toBe(false);
  });

  it('explains a 409 on an e-mail change as a linked app account, not a duplicate CPF', async () => {
    server.use(
      http.put(`${API}/api/patients/p-1`, () =>
        HttpResponse.json({ title: 'linked' }, { status: 409 }),
      ),
    );
    const form = create(patient({ email: 'ana@exemplo.com' }));
    form.form.patchValue({ email: 'outro@exemplo.com' });
    await form.save();
    expect(form.form.controls.email.errors?.['server']).toBe('patients.errors.emailLinked');
    expect(form.errorKey('email')).toBe('patients.errors.emailLinked');
    expect(form.form.controls.cpf.errors?.['server']).toBeUndefined();
    expect(form.failed()).toBe(false);
  });

  it('maps ProblemDetails keys, including address fields and guardian', () => {
    const form = create();
    const matched = form.applyServerErrors({
      mobile: ['x'],
      'address.cep': ['x'],
      guardianPatientId: ['x'],
      unknown: ['x'],
    });
    expect(matched).toBe(true);
    expect(form.form.controls.mobile.errors?.['server']).toBe(true);
    expect(form.form.controls.cep.errors?.['server']).toBe(true);
    expect(form.guardianError()).toBe(true);
    expect(form.applyServerErrors({ unknown: ['x'] })).toBe(false);
  });

  it('keeps CPF read-only (disabled) when editing and does not send it', async () => {
    let body: Record<string, unknown> | null = null;
    server.use(
      http.put<never, Record<string, unknown>>(`${API}/api/patients/p-1`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json(patient());
      }),
    );
    const form = create(patient());
    expect(form.form.controls.cpf.disabled).toBe(true);
    expect(form.form.controls.cpf.value).toBe('529.982.247-25');
    expect(form.form.controls.mobile.value).toBe('(11) 91234-5678');
    await form.save();
    expect(body).not.toBeNull();
    expect(body).not.toHaveProperty('cpf');
  });

  describe('tabs', () => {
    const ids = (form: ReturnType<typeof create>) => form.tabItems().map((t) => t.id);
    const flagged = (form: ReturnType<typeof create>) =>
      form
        .tabItems()
        .filter((t) => t.invalid)
        .map((t) => t.id);

    it('groups fields in personal data and address; guardian tab only for a new minor', () => {
      const form = create();
      expect(ids(form)).toEqual(['personal', 'address']);
      form.form.patchValue({ birthDate: yearsAgo(10) });
      expect(ids(form)).toEqual(['personal', 'guardian', 'address']);
      TestBed.resetTestingModule();
      expect(ids(create(patient()))).toEqual(['personal', 'address']);
    });

    it('opens the tab of the first invalid field and flags every tab with errors', async () => {
      const form = create();
      form.form.patchValue({ ...adult, cep: '123' });
      form.activeTab.set('address');
      await form.save();
      expect(form.activeTab()).toBe('address');
      expect(flagged(form)).toEqual(['address']);

      form.form.patchValue({ fullName: '' });
      form.activeTab.set('address');
      await form.save();
      expect(form.activeTab()).toBe('personal');
      expect(flagged(form)).toEqual(['personal', 'address']);
    });

    it('opens the guardian tab when a minor has no guardian', async () => {
      const form = create();
      form.form.patchValue({ ...adult, birthDate: yearsAgo(10) });
      await form.save();
      expect(form.activeTab()).toBe('guardian');
      expect(flagged(form)).toEqual(['guardian']);
    });

    it('moves focus to the first invalid field inside the revealed tab', async () => {
      const form = create();
      document.body.appendChild(form.fixture.nativeElement);
      form.form.patchValue({ ...adult, cep: '123' });
      form.activeTab.set('personal');
      await form.save();
      form.fixture.detectChanges();
      await form.fixture.whenStable();
      expect((document.activeElement as HTMLElement | null)?.getAttribute('formcontrolname')).toBe(
        'cep',
      );
      form.fixture.nativeElement.remove();
    });

    it('also reveals a field flagged by the server', async () => {
      const form = create();
      form.form.patchValue(adult);
      form.activeTab.set('personal');
      form.applyServerErrors({ 'address.state': ['x'] });
      expect(form.activeTab()).toBe('address');
      expect(flagged(form)).toEqual(['address']);
    });

    it('falls back to a valid tab when the guardian tab disappears', async () => {
      const form = create();
      form.form.patchValue({ birthDate: yearsAgo(10) });
      form.activeTab.set('guardian');
      form.fixture.detectChanges();
      form.form.patchValue({ birthDate: adult.birthDate });
      form.fixture.detectChanges();
      form.fixture.detectChanges();
      expect(form.activeTab()).toBe('personal');
    });

    it('focuses the field requested by the record pencils', async () => {
      TestBed.configureTestingModule({
        imports: [
          TranslocoTestingModule.forRoot({
            langs: { 'pt-BR': {} },
            translocoConfig: { defaultLang: 'pt-BR' },
          }),
        ],
      });
      const fixture = TestBed.createComponent(PatientFormComponent);
      document.body.appendChild(fixture.nativeElement);
      fixture.componentRef.setInput('patient', patient());
      fixture.componentRef.setInput('focusField', 'mobile');
      fixture.detectChanges();
      await fixture.whenStable();
      expect((document.activeElement as HTMLElement | null)?.getAttribute('formcontrolname')).toBe(
        'mobile',
      );
      fixture.nativeElement.remove();
    });
  });
});
