import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ToastController } from '@ionic/angular/toast-controller';
import { SessionStore } from '../../core/session/session.store';
import { translocoTesting } from '../../i18n/testing';
import { SchedulingService } from '../agenda/scheduling.service';
import { MedicalRecordsService } from '../medical-records/medical-records.service';
import type { PendingMark } from './dentistry-rules';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { DentistryService } from './dentistry.service';
import { OdontogramPage } from './odontogram.page';

const ok = (data: unknown) => async () => ({ ok: true, data });
const fail = (status: number) => async () => ({ ok: false, status, errors: {} });
const legend = {
  conditions: ['caries', 'missing'],
  wholeToothOnly: ['missing'],
  faces: ['M', 'D', 'O', 'V', 'L'],
  permanentTeeth: [],
  deciduousTeeth: [],
  isProvisional: true,
};
const entry = {
  id: 'e-1',
  tooth: 36,
  faces: ['O'],
  kind: 'condition',
  code: 'caries',
  status: null,
  procedureId: null,
  planItemId: null,
  evolutionId: 'ev-1',
  authorUserId: 'u-1',
  authorName: 'Dr. Ana',
  recordedAt: '2026-03-05T13:00:00Z',
  voidsEntryId: null,
  voidReason: null,
  voided: false,
};
const odontogram = {
  at: '',
  dentition: 'permanent',
  teeth: [{ tooth: 36, marks: [entry] }],
  planned: [],
};
const pendingMark: PendingMark = {
  id: 1,
  tooth: 18,
  faces: [],
  kind: 'condition',
  code: 'missing',
  procedureId: null,
  name: 'Dente ausente',
  abbr: 'Aus',
};

async function settle(fixture: { detectChanges(): void; whenStable(): Promise<unknown> }) {
  await new Promise((resolve) => setTimeout(resolve));
  await fixture.whenStable();
  fixture.detectChanges();
}

const confirmAnswer = { value: true };
type Mocks = Partial<Record<keyof DentistryService, unknown>>;
async function mount(service: Mocks = {}, permissions = ['dentistry.read', 'dentistry.write']) {
  const unit = { id: 'unit-1', name: 'Centro', isActive: true };
  const calls = { createEvolution: 0 };
  const toasts: string[] = [];
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([{ path: '**', children: [] }]),
      {
        provide: SessionStore,
        useValue: {
          permissions: signal(new Set(permissions)),
          userId: signal('u-1'),
          activeUnit: signal(unit),
          context: signal({ units: [unit] }),
        },
      },
      {
        provide: ToastController,
        useValue: {
          create: async (o: { message: string }) => {
            toasts.push(o.message);
            return { present: async () => undefined };
          },
        },
      },
      { provide: ConfirmDialogService, useValue: { confirm: async () => confirmAnswer.value } },
      { provide: SchedulingService, useValue: { timeZoneOf: async () => 'America/Sao_Paulo' } },
      {
        provide: MedicalRecordsService,
        useValue: {
          createEvolution: async () => {
            calls.createEvolution++;
            return { ok: true, data: { id: 'ev-9' } };
          },
        },
      },
      {
        provide: DentistryService,
        useValue: {
          legend: ok(legend),
          procedures: ok([]),
          odontogram: ok(odontogram),
          history: ok({ tooth: 36, entries: [entry] }),
          saveEntries: ok([]),
          draft: fail(404),
          saveDraft: ok(undefined),
          deleteDraft: ok(undefined),
          ...service,
        },
      },
    ],
  });
  const fixture = TestBed.createComponent(OdontogramPage);
  fixture.componentRef.setInput('id', 'p-1');
  fixture.detectChanges();
  await settle(fixture);
  const page = fixture.componentInstance as unknown as {
    pending: { set(v: PendingMark[]): void; (): PendingMark[] };
    save(text: string): Promise<void>;
    hasPendingMarks(): boolean;
    atDate: { set(v: string | null): void };
    dentition: { set(v: string): void };
  };
  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';
  return { fixture, page, text, calls, toasts };
}

describe('OdontogramPage', () => {
  it('draws the odontogram with the saved mark in text', async () => {
    const { fixture, text } = await mount();
    expect(text()).toContain('Odontograma');
    expect(text()).toContain('Legenda provisória');
    const label = [...fixture.nativeElement.querySelectorAll('[role=button]')]
      .map((e: Element) => e.getAttribute('aria-label'))
      .find((l) => l?.startsWith('Dente 36'));
    expect(label).toContain('Cárie');
  });

  it('shows the friendly no-access screen on 403, without clinical data', async () => {
    const { text } = await mount({ odontogram: fail(403) });
    expect(text()).toContain('Você não tem acesso a este prontuário');
    expect(text()).not.toContain('Cárie');
  });

  it('offers retry on a load error', async () => {
    const { text } = await mount({ odontogram: fail(500) });
    expect(text()).toContain('Não foi possível carregar o odontograma');
  });

  it('is read only in a past date: banner shown, pending hidden', async () => {
    const { fixture, page, text } = await mount();
    page.pending.set([pendingMark]);
    page.atDate.set('2026-03-05');
    await settle(fixture);
    expect(text()).toContain('Nesta visão não dá para editar');
    expect(text()).not.toContain('alterações pendentes');
  });

  it('is read only without dentistry.write', async () => {
    const { page, fixture, text } = await mount({}, ['dentistry.read']);
    page.pending.set([pendingMark]);
    fixture.detectChanges();
    expect(text()).toContain('Nesta visão não dá para editar');
  });

  it('shows the pending bar, then saves with one evolution and clears the marks', async () => {
    const saved: unknown[] = [];
    const { fixture, page, text, calls } = await mount({
      saveEntries: async (_id: string, body: unknown) => {
        saved.push(body);
        return { ok: true, data: [] };
      },
    });
    page.pending.set([pendingMark]);
    fixture.detectChanges();
    expect(text()).toContain('1 alteração pendente');
    await page.save('Cavity found');
    expect(calls.createEvolution).toBe(1);
    expect(saved).toEqual([
      {
        evolutionId: 'ev-9',
        items: [
          {
            tooth: 18,
            faces: [],
            kind: 'condition',
            code: 'missing',
            procedureId: null,
            status: null,
          },
        ],
      },
    ]);
    expect(page.pending()).toEqual([]);
  });

  it('keeps the marks pending on a failed batch and retries without a second evolution', async () => {
    let attempts = 0;
    const { page, calls } = await mount({
      saveEntries: async () =>
        ++attempts === 1 ? { ok: false, status: 0, errors: {} } : { ok: true, data: [] },
    });
    page.pending.set([pendingMark]);
    await page.save('Cavity found');
    expect(page.pending()).toHaveLength(1);
    await page.save('Cavity found');
    expect(page.pending()).toEqual([]);
    expect(calls.createEvolution).toBe(1);
  });

  it('keeps the pending marks when the save is denied with 403 and shows no access', async () => {
    const { page, text, fixture } = await mount({ saveEntries: fail(403) });
    page.pending.set([pendingMark]);
    await page.save('x');
    fixture.detectChanges();
    expect(text()).toContain('Você não tem acesso a este prontuário');
    expect(page.pending()).toHaveLength(1);
  });

  describe('void', () => {
    interface VoidPage {
      askVoid(m: unknown): void;
      confirmVoid(m: unknown, reason: string): Promise<void>;
      open(tooth: number): Promise<void>;
      voiding: () => unknown;
      voidError: () => unknown;
      voidAlert: () => unknown;
      history: () => { key: string; voided?: boolean }[] | null;
    }
    const mark = { key: 'e-1', tooth: 36, faces: ['O'], state: 'saved', authorUserId: 'u-1' };

    async function voidWith(result: unknown, extra: Mocks = {}) {
      const calls: string[] = [];
      let odontogramLoads = 0;
      const mounted = await mount({
        voidEntry: async (p: string, e: string, r: string) => {
          calls.push(`${p}/${e}/${r}`);
          return result;
        },
        odontogram: async () => {
          odontogramLoads++;
          return { ok: true, data: odontogram };
        },
        ...extra,
      });
      const page = mounted.fixture.componentInstance as unknown as VoidPage;
      page.askVoid(mark);
      const loadsBefore = odontogramLoads;
      await page.confirmVoid(mark, 'Dente errado');
      await settle(mounted.fixture);
      return { ...mounted, page, calls, reloads: () => odontogramLoads - loadsBefore };
    }

    it('voids, toasts, closes and reloads odontogram and history', async () => {
      const voidedHistory = {
        tooth: 36,
        entries: [
          { ...entry, voided: true },
          { ...entry, id: 'v-1', voidsEntryId: 'e-1', voidReason: 'Dente errado' },
        ],
      };
      const { page, calls, toasts, reloads } = await voidWith(
        { ok: true, data: {} },
        { history: ok(voidedHistory) },
      );
      expect(calls).toEqual(['p-1/e-1/Dente errado']);
      expect(toasts).toEqual(['Lançamento anulado']);
      expect(page.voiding()).toBeNull();
      expect(reloads()).toBe(1);
      expect(page.history()).toMatchObject([{ key: 'e-1', voided: true }]);
    });

    it('keeps the dialog with a field error on 400', async () => {
      const { page, toasts } = await voidWith({ ok: false, status: 400, errors: {} });
      expect(page.voiding()).not.toBeNull();
      expect(page.voidError()).toBe('reason');
      expect(toasts).toEqual([]);
    });

    it('keeps the dialog to retry on network failure', async () => {
      const { page } = await voidWith({ ok: false, status: 0, errors: {} });
      expect(page.voiding()).not.toBeNull();
      expect(page.voidError()).toBe('network');
    });

    it('closes, alerts and reloads the history on 409 (already voided)', async () => {
      let historyLoads = 0;
      const { page } = await voidWith(
        { ok: false, status: 409, errors: {} },
        {
          history: async () => {
            historyLoads++;
            return { ok: true, data: { tooth: 36, entries: [entry] } };
          },
        },
      );
      expect(page.voiding()).toBeNull();
      expect(page.voidAlert()).toBe('dentistry.void.gone');
      expect(historyLoads).toBe(1);
    });

    it('closes and explains on 403', async () => {
      const { page } = await voidWith({ ok: false, status: 403, errors: {} });
      expect(page.voiding()).toBeNull();
      expect(page.voidAlert()).toBe('dentistry.void.forbidden');
    });
  });

  describe('draft', () => {
    const draftItems = [
      {
        tooth: 36,
        faces: ['O'],
        kind: 'condition',
        code: 'caries',
        procedureId: null,
        status: null,
      },
      { tooth: 18, faces: [], kind: 'condition', code: 'missing', procedureId: null, status: null },
    ];
    const draft = ok({ items: draftItems, version: 2, updatedAt: '2026-03-05T13:00:00Z' });
    const buttons = (fixture: { nativeElement: HTMLElement }) =>
      [...fixture.nativeElement.querySelectorAll('ion-button')] as HTMLElement[];
    const click = (fixture: { nativeElement: HTMLElement }, label: string) =>
      buttons(fixture)
        .find((b) => b.textContent?.trim() === label)!
        .click();

    beforeEach(() => (confirmAnswer.value = true));

    it('offers restore/discard and restores, dropping the already recorded mark', async () => {
      const { fixture, page, text } = await mount({ draft });
      expect(text()).toContain('Você tem 2 marcações não salvas de');
      click(fixture, 'Restaurar');
      await settle(fixture);
      expect(page.pending().map((p) => p.tooth)).toEqual([18]);
      expect(text()).toContain('1 marcação já estava registrada');
      expect(text()).not.toContain('marcações não salvas de');
    });

    it('discard asks to confirm and deletes the draft', async () => {
      const deleteDraft = vi.fn(async () => ({ ok: true, data: undefined }));
      const { fixture, text } = await mount({ draft, deleteDraft });
      confirmAnswer.value = false;
      click(fixture, 'Descartar');
      await settle(fixture);
      expect(deleteDraft).not.toHaveBeenCalled();
      confirmAnswer.value = true;
      click(fixture, 'Descartar');
      await settle(fixture);
      expect(deleteDraft).toHaveBeenCalledWith('p-1');
      expect(text()).not.toContain('marcações não salvas de');
    });

    it('shows no banner without a draft and guards leaving only while unsynced', async () => {
      let fake = false;
      try {
        const saveDraft = vi
          .fn()
          .mockResolvedValueOnce({ ok: false, status: 0, errors: {} })
          .mockResolvedValue({ ok: true, data: { items: [], version: 1, updatedAt: '' } });
        const { fixture, page, text } = await mount({ saveDraft });
        expect(text()).not.toContain('não salvas de');
        vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
        fake = true;
        page.pending.set([pendingMark]);
        fixture.detectChanges();
        await vi.advanceTimersByTimeAsync(1000);
        fixture.detectChanges();
        expect(page.hasPendingMarks()).toBe(true);
        expect(text()).toContain('Não salvo');
        page.pending.set([pendingMark, { ...pendingMark, id: 2, tooth: 17 }]);
        fixture.detectChanges();
        await vi.advanceTimersByTimeAsync(1000);
        fixture.detectChanges();
        expect(page.hasPendingMarks()).toBe(false);
        expect(text()).not.toContain('Não salvo');
      } finally {
        if (fake) vi.useRealTimers();
      }
    });
  });
});
