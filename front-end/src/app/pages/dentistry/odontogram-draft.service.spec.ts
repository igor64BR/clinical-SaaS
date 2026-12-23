import { TestBed } from '@angular/core/testing';
import { DentistryService } from './dentistry.service';
import { OdontogramDraftService } from './odontogram-draft.service';
import { splitRestorable } from './dentistry-rules';

const item = (tooth: number, code = 'caries', faces: string[] = ['O']) => ({
  tooth,
  faces,
  kind: 'condition',
  code,
  procedureId: null,
  status: null,
});
const ok = <T>(data: T) => ({ ok: true as const, data });
const fail = (status: number) => ({ ok: false as const, status, errors: {} });

function setup(api: Record<string, unknown>) {
  TestBed.configureTestingModule({
    providers: [OdontogramDraftService, { provide: DentistryService, useValue: api }],
  });
  return TestBed.inject(OdontogramDraftService);
}

describe('OdontogramDraftService', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('debounces 1 s: only the last change is sent', async () => {
    const saveDraft = vi.fn(async () => ok({ items: [], version: 1, updatedAt: '' }));
    const svc = setup({ draft: async () => fail(404), saveDraft });
    await svc.open('p-1');
    svc.schedule([item(14)]);
    await vi.advanceTimersByTimeAsync(600);
    svc.schedule([item(14), item(15)]);
    await vi.advanceTimersByTimeAsync(999);
    expect(saveDraft).not.toHaveBeenCalled();
    await vi.advanceTimersByTimeAsync(1);
    expect(saveDraft).toHaveBeenCalledTimes(1);
    expect(saveDraft).toHaveBeenCalledWith('p-1', [item(14), item(15)], null);
    expect(svc.unsynced()).toBe(false);
  });

  it('sends the last known version in If-Match', async () => {
    const saveDraft = vi
      .fn()
      .mockResolvedValueOnce(ok({ items: [], version: 3, updatedAt: '' }))
      .mockResolvedValueOnce(ok({ items: [], version: 4, updatedAt: '' }));
    const svc = setup({ draft: async () => fail(404), saveDraft });
    await svc.open('p-1');
    svc.schedule([item(14)]);
    await vi.advanceTimersByTimeAsync(1000);
    svc.schedule([item(14), item(15)]);
    await vi.advanceTimersByTimeAsync(1000);
    expect(saveDraft.mock.calls[1][2]).toBe('3');
  });

  it('on 412 loads the server draft and flags the conflict', async () => {
    const server = { items: [item(36)], version: 9, updatedAt: '2026-03-05T13:00:00Z' };
    const draft = vi.fn().mockResolvedValueOnce(fail(404)).mockResolvedValueOnce(ok(server));
    const svc = setup({ draft, saveDraft: async () => fail(412) });
    await svc.open('p-1');
    svc.schedule([item(14)]);
    await vi.advanceTimersByTimeAsync(1000);
    expect(svc.conflict()).toBe(true);
    expect(svc.remote()).toEqual([item(36)]);
    expect(svc.unsynced()).toBe(false);
  });

  it('does not overwrite an offered draft until the user decides', async () => {
    const saveDraft = vi.fn(async () => ok({ items: [], version: 2, updatedAt: '' }));
    const svc = setup({
      draft: async () => ok({ items: [item(36)], version: 1, updatedAt: '2026-03-05T13:00:00Z' }),
      saveDraft,
    });
    await svc.open('p-1');
    expect(svc.offered()?.items).toHaveLength(1);
    svc.schedule([item(14)]);
    await vi.advanceTimersByTimeAsync(5000);
    expect(saveDraft).not.toHaveBeenCalled();
    svc.accept();
    svc.schedule([item(14)]);
    await vi.advanceTimersByTimeAsync(1000);
    expect(saveDraft).toHaveBeenCalledWith('p-1', [item(14)], '1');
  });

  it('treats 404 on open as no draft, and 204 on save as deleted', async () => {
    const saveDraft = vi
      .fn()
      .mockResolvedValueOnce(ok({ items: [], version: 1, updatedAt: '' }))
      .mockResolvedValueOnce(ok(undefined))
      .mockResolvedValueOnce(ok({ items: [], version: 1, updatedAt: '' }));
    const svc = setup({ draft: async () => fail(404), saveDraft });
    await svc.open('p-1');
    expect(svc.offered()).toBeNull();
    svc.schedule([item(14)]);
    await vi.advanceTimersByTimeAsync(1000);
    svc.schedule([]);
    await vi.advanceTimersByTimeAsync(1000);
    expect(saveDraft).toHaveBeenLastCalledWith('p-1', [], '1');
    svc.schedule([item(15)]);
    await vi.advanceTimersByTimeAsync(1000);
    expect(saveDraft).toHaveBeenLastCalledWith('p-1', [item(15)], null);
  });

  it('flags unsynced on failure and retries on the next change', async () => {
    const saveDraft = vi
      .fn()
      .mockResolvedValueOnce(fail(0))
      .mockResolvedValueOnce(ok({ items: [], version: 1, updatedAt: '' }));
    const svc = setup({ draft: async () => fail(404), saveDraft });
    await svc.open('p-1');
    svc.schedule([item(14)]);
    await vi.advanceTimersByTimeAsync(1000);
    expect(svc.unsynced()).toBe(true);
    svc.schedule([item(14), item(15)]);
    await vi.advanceTimersByTimeAsync(1000);
    expect(svc.unsynced()).toBe(false);
  });

  it('never touches web storage', async () => {
    const spies = [Storage.prototype.setItem, Storage.prototype.getItem].map((m) =>
      vi.spyOn(Storage.prototype, m.name as 'setItem'),
    );
    const idb = 'indexedDB' in globalThis ? vi.spyOn(globalThis.indexedDB, 'open') : null;
    const svc = setup({
      draft: async () => ok({ items: [item(36)], version: 1, updatedAt: '' }),
      saveDraft: async () => ok({ items: [], version: 2, updatedAt: '' }),
      deleteDraft: async () => ok(undefined),
    });
    await svc.open('p-1');
    svc.accept();
    svc.schedule([item(14)]);
    await vi.advanceTimersByTimeAsync(1000);
    await svc.discard();
    spies.forEach((s) => expect(s).not.toHaveBeenCalled());
    if (idb) expect(idb).not.toHaveBeenCalled();
    expect(localStorage.length + sessionStorage.length).toBe(0);
  });
});

describe('splitRestorable', () => {
  const active = [{ tooth: 36, faces: ['O', 'D'], code: 'caries' }];
  it('drops items whose faces already have the same code', () => {
    const { restore, alreadyRecorded } = splitRestorable(
      [item(36, 'caries', ['O']), item(36, 'caries', ['V']), item(36, 'restoration', ['O'])],
      active,
    );
    expect(alreadyRecorded).toHaveLength(1);
    expect(restore.map((i) => i.faces)).toEqual([['V'], ['O']]);
  });
});
