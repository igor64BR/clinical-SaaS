import type { PlanSummaryResponse } from '../../api/generated/types.gen';
import {
  canCreateVersion,
  canEditDraft,
  defaultPlan,
  formatMoney,
  groupByStage,
  isStale,
  rowsTotal,
  validateRow,
  type DraftRow,
} from './plan-rules';

const plan = (over: Partial<PlanSummaryResponse>): PlanSummaryResponse => ({
  id: 'x',
  version: 1,
  status: 'active',
  authorUserId: 'u-1',
  authorName: 'Dr. Ana',
  createdAt: '',
  basedOnId: null,
  revision: 0,
  itemCount: 1,
  total: 100,
  ...over,
});
const fields = { procedureId: 'p', tooth: '', quantity: '1', unitPrice: '10,50', stage: '1' };

describe('plan rules', () => {
  it('formats money in pt-BR', () => {
    expect(formatMoney('1234.5').replace(/\s/g, ' ')).toBe('R$ 1.234,50');
  });

  it('groups by stage in order', () => {
    const groups = groupByStage([{ stage: 2 }, { stage: '1' }, { stage: 2 }]);
    expect(groups.map((g) => [g.stage, g.rows.length])).toEqual([
      [1, 1],
      [2, 2],
    ]);
  });

  it('sums lines without float drift', () => {
    const rows = [
      { quantity: 3, unitPrice: 0.1 },
      { quantity: 1, unitPrice: 0.2 },
    ] as DraftRow[];
    expect(rowsTotal(rows)).toBe(0.5);
  });

  it('opens on the active plan, then the draft, then the newest', () => {
    const active = plan({ id: 'a' });
    const draft = plan({ id: 'd', status: 'draft' });
    const old = plan({ id: 'o', status: 'superseded' });
    expect(defaultPlan([draft, active, old])?.id).toBe('a');
    expect(defaultPlan([draft, old])?.id).toBe('d');
    expect(defaultPlan([old])?.id).toBe('o');
    expect(defaultPlan([draft, active, old], 'u-1')?.id).toBe('d');
    expect(defaultPlan([draft, active, old], 'u-2')?.id).toBe('a');
    expect(defaultPlan([])).toBeUndefined();
  });

  it('lets only the author edit a draft', () => {
    const draft = plan({ status: 'draft' });
    expect(canEditDraft(draft, 'u-1')).toBe(true);
    expect(canEditDraft(draft, 'u-2')).toBe(false);
    expect(canEditDraft(plan({}), 'u-1')).toBe(false);
  });

  it('offers a new version only with write permission and no open draft', () => {
    expect(canCreateVersion([plan({})], true)).toBe(true);
    expect(canCreateVersion([plan({}), plan({ status: 'draft' })], true)).toBe(false);
    expect(canCreateVersion([plan({})], false)).toBe(false);
    expect(canCreateVersion([], true)).toBe(false);
  });

  it('treats 409, 412 and 428 as a stale draft', () => {
    expect([409, 412, 428].every(isStale)).toBe(true);
    expect(isStale(500)).toBe(false);
  });

  it('validates a row', () => {
    expect(validateRow(fields)).toEqual([]);
    expect(
      validateRow({
        ...fields,
        procedureId: '',
        tooth: '99',
        quantity: '0',
        unitPrice: '',
        stage: 'a',
      }),
    ).toEqual(['procedure', 'tooth', 'quantity', 'price', 'stage']);
  });
});
