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
  return fixture.componentInstance;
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
});
