import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { EvolutionResponse, MedicalRecordResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { translocoTesting } from '../../i18n/testing';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { SchedulingService } from '../agenda/scheduling.service';
import { EvolutionDetailPage } from './evolution-detail.page';
import { EvolutionFormPage } from './evolution-form.page';
import { MedicalRecordsService } from './medical-records.service';
import { MedicalRecordPage } from './record.page';
import { unsavedChangesGuard } from './unsaved-changes.guard';

const base = { authorUserId: 'u-author', authorName: 'Dr. Ana', unitId: 'unit-1' };
const evolution = (over: Partial<EvolutionResponse> = {}): EvolutionResponse => ({
  ...base,
  id: 'e-1',
  text: 'Patient reports pain',
  appointmentId: null,
  specialtyPayload: null,
  createdAt: '2026-12-23T15:00:00Z',
  addenda: [],
  ...over,
});
const addendum = (id: string, reason: string) => ({
  ...base,
  id,
  reason,
  text: `text ${id}`,
  createdAt: '2026-12-24T10:00:00Z',
});
const page = (items: EvolutionResponse[], total = items.length) => ({
  items,
  page: 1,
  pageSize: 20,
  total,
});
const record = (over: Partial<MedicalRecordResponse> = {}): MedicalRecordResponse => ({
  id: 'r-1',
  patientId: 'p-1',
  patientName: 'Maria Souza',
  alerts: [],
  anamnesis: null,
  evolutions: page([]),
  ...over,
});
const ok = (data: unknown) => async () => ({ ok: true, data });
const fail = (status: number) => async () => ({ ok: false, status, errors: {} });
const appt = (id: string, status: string, patient: string) => ({
  id,
  status,
  serviceName: id,
  startsAt: '2026-12-23T15:00:00Z',
  patient: { id: patient },
});

type Mocks = Partial<Record<keyof MedicalRecordsService, unknown>>;
function setup(service: Mocks = {}, userId = 'u-author', permissions = ['medical-records.read']) {
  const unit = { id: 'unit-1', name: 'Centro', isActive: true };
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([{ path: '**', children: [] }]),
      {
        provide: SessionStore,
        useValue: {
          permissions: signal(new Set(permissions)),
          activeUnit: signal(unit),
          context: signal({ user: { id: userId }, units: [unit] }),
        },
      },
      {
        provide: MedicalRecordsService,
        useValue: { zoneOf: async () => 'America/Sao_Paulo', ...service },
      },
      {
        provide: SchedulingService,
        useValue: {
          timeZoneOf: async () => 'America/Sao_Paulo',
          list: ok([]),
        },
      },
    ],
  });
}

/** Lets mocked promises and effects finish, re-rendering between ticks. */
async function settle(fixture: { detectChanges(): void }): Promise<void> {
  for (let i = 0; i < 6; i++) {
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve));
  }
  fixture.detectChanges();
}

async function render<T>(type: new () => T, inputs: Record<string, string>) {
  const fixture = TestBed.createComponent(type);
  for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
  await settle(fixture);
  return { fixture, el: fixture.nativeElement as HTMLElement };
}

const text = async (type: new () => unknown, inputs: Record<string, string>) =>
  (await render(type, inputs)).el.textContent;
const type = (el: Element, selector: string, value: string) => {
  const field = el.querySelector<HTMLInputElement>(selector)!;
  field.value = value;
  field.dispatchEvent(new Event('input'));
};
const submit = (el: Element) => el.querySelector('form')!.dispatchEvent(new Event('submit'));
const NO_ACCESS = 'Você não tem acesso a este prontuário';

describe('MedicalRecordPage', () => {
  const alerts = [{ source: 'anamnesis', key: 'allergies', value: 'Penicillin' }];

  it('shows the alert block before anamnesis and evolutions', async () => {
    setup({ record: ok(record({ alerts, evolutions: page([evolution()]) })) });
    const { el } = await render(MedicalRecordPage, { id: 'p-1' });
    const alert = el.querySelector('app-alert-banner')!;
    expect(alert.textContent).toContain('Alergias');
    expect(alert.textContent).toContain('Penicillin');
    const next = el.querySelector('section.block')!;
    expect(alert.compareDocumentPosition(next) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(el.querySelector('.card')!.textContent).toContain('Dr. Ana');
    expect(el.querySelector('.card')!.textContent).toContain('23/12/2026 12:00');
  });

  it('summarises the current anamnesis, or offers to fill it', async () => {
    const anamnesis = {
      id: 'v-1',
      version: 2,
      templateSpecialty: 'dentistry',
      templateVersion: 'provisional-1',
      answers: { allergies: 'Latex', smoker: false, 'systemic-conditions': ['hiv'] },
      alertNote: null,
      authorUserId: 'u-author',
      unitId: 'unit-1',
      createdAt: '2026-12-23T15:00:00Z',
    };
    setup({ record: ok(record({ anamnesis })) });
    const { el } = await render(MedicalRecordPage, { id: 'p-1' });
    expect(el.textContent).toContain('Versão 2 · 23/12/2026 12:00');
    expect(el.textContent).toContain('Latex');
    expect(el.textContent).toContain('Atualizar anamnese');
    TestBed.resetTestingModule();
    setup({ record: ok(record()) });
    expect(await text(MedicalRecordPage, { id: 'p-1' })).toContain('Preencher anamnese');
  });

  it('shows the empty state for a patient without records', async () => {
    setup({ record: ok(record()) });
    expect(await text(MedicalRecordPage, { id: 'p-1' })).toContain('Nenhum registro clínico ainda');
  });

  it('shows "no access" without the permission and never requests data', async () => {
    const record = vi.fn();
    setup({ record }, 'u', []);
    expect(await text(MedicalRecordPage, { id: 'p-1' })).toContain(NO_ACCESS);
    expect(record).not.toHaveBeenCalled();
  });

  it('shows "no access" on 403 without clinical content', async () => {
    setup({ record: fail(403) });
    const { el } = await render(MedicalRecordPage, { id: 'p-1' });
    expect(el.textContent).toContain(NO_ACCESS);
    expect(el.querySelector('.card')).toBeNull();
  });

  it('loads the next page on "Carregar mais"', async () => {
    const evolutions = vi.fn(ok(page([evolution({ id: 'e-2' })], 2)));
    setup({ evolutions, record: ok(record({ evolutions: page([evolution()], 2) })) });
    const { fixture, el } = await render(MedicalRecordPage, { id: 'p-1' });
    el.querySelector<HTMLElement>('.more ion-button')!.click();
    await settle(fixture);
    expect(evolutions).toHaveBeenCalledWith('p-1', 2);
    expect(el.querySelectorAll('.card')).toHaveLength(2);
  });
});

describe('EvolutionDetailPage', () => {
  const ids = { id: 'p-1', evolutionId: 'e-1' };

  it('offers the addendum only to the author, and never edit or delete', async () => {
    setup({ evolution: ok(evolution()) });
    const author = await text(EvolutionDetailPage, ids);
    expect(author).toContain('Adicionar adendo');
    expect(author).not.toMatch(/Editar|Apagar|Excluir/);
    TestBed.resetTestingModule();
    setup({ evolution: ok(evolution()) }, 'u-other');
    const other = await text(EvolutionDetailPage, ids);
    expect(other).toContain('Patient reports pain');
    expect(other).not.toContain('Adicionar adendo');
  });

  it('validates the addendum and appends it after the existing ones', async () => {
    const addAddendum = vi.fn(async (_p: string, _e: string, b: object) => ({
      ok: true,
      data: { ...addendum('a-9', 'x'), ...b },
    }));
    setup({ evolution: ok(evolution({ addenda: [addendum('a-1', 'First')] })), addAddendum });
    const { fixture, el } = await render(EvolutionDetailPage, ids);
    el.querySelector<HTMLElement>('ion-button')!.click();
    fixture.detectChanges();
    submit(el);
    fixture.detectChanges();
    expect(el.querySelector('form')!.textContent).toContain('Informe o motivo');
    expect(el.querySelector('form')!.textContent).toContain('Descreva o adendo');
    expect(addAddendum).not.toHaveBeenCalled();

    type(el, 'form input', 'Wrong dose');
    type(el, 'form textarea', 'Dose was 5 mg');
    submit(el);
    await settle(fixture);
    expect(addAddendum).toHaveBeenCalledWith('p-1', 'e-1', {
      reason: 'Wrong dose',
      text: 'Dose was 5 mg',
    });
    const items = el.querySelectorAll('.addendum');
    expect(items[0].textContent).toContain('First');
    expect(items[1].textContent).toContain('Dose was 5 mg');
    expect(el.querySelector('form')).toBeNull();
  });
});

describe('EvolutionFormPage', () => {
  it('blocks an empty text and sends nothing', async () => {
    const createEvolution = vi.fn();
    setup({ createEvolution });
    const { fixture, el } = await render(EvolutionFormPage, { id: 'p-1' });
    submit(el);
    fixture.detectChanges();
    expect(el.textContent).toContain('Descreva a evolução');
    expect(createEvolution).not.toHaveBeenCalled();
  });

  it('reports unsaved text to the leave guard, which asks for confirmation', async () => {
    setup();
    const { fixture, el } = await render(EvolutionFormPage, { id: 'p-1' });
    const form = fixture.componentInstance;
    expect(form.hasUnsavedChanges()).toBe(false);
    type(el, 'textarea', 'draft');
    expect(form.hasUnsavedChanges()).toBe(true);
    const dialog = TestBed.inject(ConfirmDialogService);
    const leave = TestBed.runInInjectionContext(
      () => unsavedChangesGuard(form, null!, null!, null!) as Promise<boolean>,
    );
    expect(dialog.request()).not.toBeNull();
    dialog.resolve(false);
    expect(await leave).toBe(false);
  });

  it("lists the patient's live appointments of the day and pre-selects the one from the agenda", async () => {
    setup();
    const list = ok([
      appt('ap-1', 'Confirmed', 'p-1'),
      appt('ap-2', 'CancelledByClinic', 'p-1'),
      appt('ap-3', 'Confirmed', 'p-2'),
    ]);
    TestBed.overrideProvider(SchedulingService, {
      useValue: { timeZoneOf: async () => 'America/Sao_Paulo', list },
    });
    const { el } = await render(EvolutionFormPage, { id: 'p-1', appointmentId: 'ap-1' });
    const select = el.querySelector('select')!;
    expect(select.querySelectorAll('option')).toHaveLength(2);
    expect(select.value).toBe('ap-1');
  });

  it('saves the trimmed text and stops warning', async () => {
    const createEvolution = vi.fn(ok(evolution()));
    setup({ createEvolution });
    const { fixture, el } = await render(EvolutionFormPage, { id: 'p-1' });
    type(el, 'textarea', ' New note ');
    submit(el);
    await settle(fixture);
    expect(createEvolution).toHaveBeenCalledWith('p-1', {
      text: 'New note',
      appointmentId: null,
      specialtyPayload: null,
    });
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });
});
