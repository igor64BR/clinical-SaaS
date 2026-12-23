import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import type { AnamnesisVersionResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { translocoTesting } from '../../i18n/testing';
import { AnamnesisPage } from './anamnesis.page';
import { MedicalRecordsService } from './medical-records.service';

const field = (key: string, type: string, extra = {}) => ({
  key,
  type,
  required: false,
  isAlert: false,
  options: [],
  ...extra,
});
const template = (isProvisional = true) => ({
  specialty: 'dentistry',
  version: 'provisional-1',
  isProvisional,
  fields: [
    field('chief-complaint', 'Text', { required: true }),
    field('allergies', 'Text', { isAlert: true }),
    field('uses-anticoagulant', 'Boolean'),
    field('systemic-conditions', 'MultiChoice', { options: ['diabetes', 'hiv'] }),
  ],
});
const version = (n: number, answers: object): AnamnesisVersionResponse => ({
  id: `v-${n}`,
  version: n,
  templateSpecialty: 'dentistry',
  templateVersion: 'provisional-1',
  answers,
  alertNote: null,
  authorUserId: 'u-1',
  unitId: 'unit-1',
  createdAt: '2026-12-23T15:00:00Z',
});
const ok = (data: unknown) => async () => ({ ok: true, data });

async function setup(service: object) {
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([{ path: '**', children: [] }]),
      {
        provide: SessionStore,
        useValue: {
          permissions: signal(new Set(['medical-records.read'])),
          activeUnit: signal({ id: 'unit-1' }),
        },
      },
      {
        provide: MedicalRecordsService,
        useValue: { zoneOf: async () => 'America/Sao_Paulo', ...service },
      },
    ],
  });
  const fixture = TestBed.createComponent(AnamnesisPage);
  fixture.componentRef.setInput('id', 'p-1');
  const settle = async () => {
    for (let i = 0; i < 6; i++) {
      fixture.detectChanges();
      await new Promise((resolve) => setTimeout(resolve));
    }
  };
  await settle();
  return { fixture, el: fixture.nativeElement as HTMLElement, settle };
}

const fill = (el: Element, selector: string, value: string) => {
  const input = el.querySelector<HTMLInputElement>(selector)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
};
const submit = (el: Element) => el.querySelector('form')!.dispatchEvent(new Event('submit'));

describe('AnamnesisPage', () => {
  const versions = ok([
    version(2, { 'chief-complaint': 'Pain' }),
    version(1, { allergies: 'Latex' }),
  ]);

  it('builds the form from the template and starts from the current version', async () => {
    const { el } = await setup({ template: ok(template()), anamnesisVersions: versions });
    expect(el.textContent).toContain('Modelo provisório');
    expect(el.querySelectorAll('textarea')).toHaveLength(3);
    expect(el.querySelectorAll('input[type="checkbox"]')).toHaveLength(2);
    expect(el.textContent).toContain('Gera alerta no topo do prontuário');
    expect(el.querySelector<HTMLTextAreaElement>('#f-chief-complaint')!.value).toBe('Pain');
    expect(el.querySelector('details')!.textContent).toContain('Latex');
  });

  it('hides the provisional seal for a final template', async () => {
    const { el } = await setup({ template: ok(template(false)), anamnesisVersions: ok([]) });
    expect(el.textContent).not.toContain('Modelo provisório');
    expect(el.textContent).toContain('Nenhuma versão anterior');
  });

  it('requires the required fields before sending', async () => {
    const saveAnamnesis = vi.fn();
    const { el, settle } = await setup({
      template: ok(template()),
      anamnesisVersions: ok([]),
      saveAnamnesis,
    });
    submit(el);
    await settle();
    expect(el.textContent).toContain('Preencha este campo');
    expect(saveAnamnesis).not.toHaveBeenCalled();
  });

  it('sends only answered fields and returns to the record', async () => {
    const saveAnamnesis = vi.fn(ok(version(1, {})));
    const { el, settle } = await setup({
      template: ok(template()),
      anamnesisVersions: ok([]),
      saveAnamnesis,
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate');
    fill(el, '#f-chief-complaint', ' Pain ');
    const select = el.querySelector<HTMLSelectElement>('#f-uses-anticoagulant')!;
    select.value = 'false';
    select.dispatchEvent(new Event('change'));
    el.querySelectorAll<HTMLInputElement>('input[type="checkbox"]')[1].click();
    submit(el);
    await settle();
    expect(saveAnamnesis).toHaveBeenCalledWith('p-1', {
      answers: {
        'chief-complaint': 'Pain',
        'uses-anticoagulant': false,
        'systemic-conditions': ['hiv'],
      },
      alertNote: null,
    });
    expect(navigate).toHaveBeenCalledWith(['/app/pacientes', 'p-1', 'prontuario']);
  });

  it('on 409 warns about the newer version and reloads the data', async () => {
    let calls = 0;
    const anamnesisVersions = async () => ({
      ok: true,
      data: [
        version(++calls + 1, { 'chief-complaint': calls > 1 ? 'From the colleague' : 'Mine' }),
      ],
    });
    const saveAnamnesis = async () => ({ ok: false, status: 409, errors: {} });
    const { el, settle } = await setup({
      template: ok(template()),
      anamnesisVersions,
      saveAnamnesis,
    });
    submit(el);
    await settle();
    expect(el.textContent).toContain('Outro profissional salvou uma versão mais nova');
    expect(el.querySelector<HTMLTextAreaElement>('#f-chief-complaint')!.value).toBe(
      'From the colleague',
    );
  });

  it('shows no access on 403', async () => {
    const denied = async () => ({ ok: false, status: 403, errors: {} });
    const { el } = await setup({ template: denied, anamnesisVersions: denied });
    expect(el.textContent).toContain('Você não tem acesso a este prontuário');
  });
});
