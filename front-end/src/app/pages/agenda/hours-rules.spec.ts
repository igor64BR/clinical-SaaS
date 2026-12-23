import { canDeleteException, canEditHours, toRows, validateRows } from './hours-rules';

const row = (key: number, day: number, start: string, end: string) => ({ key, day, start, end });

describe('validateRows', () => {
  it('accepts adjacent ranges of the same day', () => {
    expect(validateRows([row(0, 1, '08:00', '12:00'), row(1, 1, '12:00', '18:00')]).size).toBe(0);
  });

  it('flags overlapping ranges on the later one', () => {
    const issues = validateRows([row(0, 1, '08:00', '12:00'), row(1, 1, '11:00', '18:00')]);
    expect(issues.get(1)).toBe('overlap');
    expect(issues.has(0)).toBe(false);
  });

  it('does not mix different days', () => {
    expect(validateRows([row(0, 1, '08:00', '12:00'), row(1, 2, '08:00', '12:00')]).size).toBe(0);
  });

  it('flags empty times and end not after start', () => {
    const issues = validateRows([row(0, 1, '', '12:00'), row(1, 2, '12:00', '12:00')]);
    expect(issues.get(0)).toBe('incomplete');
    expect(issues.get(1)).toBe('order');
  });
});

describe('toRows', () => {
  it('orders Monday first, Sunday last, and trims seconds', () => {
    const rows = toRows([
      { dayOfWeek: 0, start: '08:00:00', end: '12:00:00' },
      { dayOfWeek: '1', start: '14:00', end: '18:00' },
      { dayOfWeek: 1, start: '08:00', end: '12:00' },
    ]);
    expect(rows.map((r) => `${r.day} ${r.start}`)).toEqual(['1 08:00', '1 14:00', '0 08:00']);
    expect(rows[2].end).toBe('12:00');
  });
});

describe('permissions', () => {
  const admin = new Set(['scheduling.write', 'scheduling.manage-hours']);
  const clinician = new Set(['scheduling.write']);
  const secretary = new Set(['scheduling.write']);

  it('admin edits any clinician', () => {
    expect(canEditHours(admin, 'u-admin', 'c-1')).toBe(true);
  });

  it('clinician edits only the own hours', () => {
    expect(canEditHours(clinician, 'c-1', 'c-1')).toBe(true);
    expect(canEditHours(clinician, 'c-1', 'c-2')).toBe(false);
  });

  it('secretary reads only', () => {
    expect(canEditHours(secretary, 's-1', 'c-1')).toBe(false);
    expect(canEditHours(new Set(['scheduling.read']), 'c-1', 'c-1')).toBe(false);
  });

  it('removes a unit-wide exception only as admin', () => {
    expect(canDeleteException(admin, 'u', { clinicianId: null })).toBe(true);
    expect(canDeleteException(clinician, 'c-1', { clinicianId: null })).toBe(false);
    expect(canDeleteException(clinician, 'c-1', { clinicianId: 'c-1' })).toBe(true);
  });
});
