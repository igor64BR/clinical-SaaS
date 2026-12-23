import type { EntryResponse } from '../../api/generated/types.gen';
import {
  canVoid,
  historyOf,
  isValidVoidReason,
  type Labeler,
  type MarkView,
} from './dentistry-rules';

const labels: Labeler = { name: (_k, code) => code, abbr: (_k, code) => code };
const entry = (over: Partial<EntryResponse> = {}): EntryResponse => ({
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
  ...over,
});

describe('void rules', () => {
  it('accepts a reason of 5 to 300 characters after trim', () => {
    expect(isValidVoidReason('erro')).toBe(false);
    expect(isValidVoidReason('   erro    ')).toBe(false);
    expect(isValidVoidReason('errei')).toBe(true);
    expect(isValidVoidReason('a'.repeat(300))).toBe(true);
    expect(isValidVoidReason('a'.repeat(301))).toBe(false);
  });

  it('folds the void entry into the entry it voids', () => {
    const rows = historyOf(
      [
        entry({ voided: true }),
        entry({
          id: 'v-1',
          voidsEntryId: 'e-1',
          voidReason: 'Dente errado',
          authorName: 'Dr. Ana',
          recordedAt: '2026-03-06T13:00:00Z',
        }),
        entry({ id: 'e-2', code: 'missing' }),
      ],
      labels,
    );
    expect(rows.map((r) => r.key)).toEqual(['e-1', 'e-2']);
    expect(rows[0]).toMatchObject({
      voided: true,
      voidReason: 'Dente errado',
      voidedBy: 'Dr. Ana',
      voidedAt: '2026-03-06T13:00:00Z',
    });
    expect(rows[1].voided).toBe(false);
  });

  it('lets only the author void a live saved entry outside read-only', () => {
    const [mark] = historyOf([entry()], labels);
    expect(canVoid(mark, 'u-1', false)).toBe(true);
    expect(canVoid(mark, 'u-2', false)).toBe(false);
    expect(canVoid(mark, 'u-1', true)).toBe(false);
    expect(canVoid(mark, null, false)).toBe(false);
    expect(canVoid({ ...mark, voided: true }, 'u-1', false)).toBe(false);
    expect(canVoid({ ...mark, state: 'pending' } as MarkView, 'u-1', false)).toBe(false);
  });
});
