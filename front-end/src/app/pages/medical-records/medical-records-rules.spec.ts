import {
  canAddAddendum,
  failureOf,
  formatDateTime,
  validateAddendum,
} from './medical-records-rules';

describe('medical records rules', () => {
  it('maps HTTP status to a screen state', () => {
    expect(failureOf(403)).toBe('no-access');
    expect(failureOf(404)).toBe('not-found');
    expect(failureOf(500)).toBe('error');
    expect(failureOf(0)).toBe('error');
  });

  it('formats date and time in the unit zone, not the browser one', () => {
    const iso = '2026-12-23T02:30:00Z';
    expect(formatDateTime(iso, 'America/Sao_Paulo')).toBe('22/12/2026 23:30');
    expect(formatDateTime(iso, 'America/Manaus')).toBe('22/12/2026 22:30');
  });

  it('lets only the author add an addendum', () => {
    expect(canAddAddendum('u-1', 'u-1')).toBe(true);
    expect(canAddAddendum('u-1', 'u-2')).toBe(false);
    expect(canAddAddendum('u-1', undefined)).toBe(false);
  });

  it('requires reason and text, ignoring blanks', () => {
    expect(validateAddendum('  ', '')).toEqual({
      reason: 'medicalRecords.addendum.reasonRequired',
      text: 'medicalRecords.addendum.textRequired',
    });
    expect(validateAddendum('Typo', 'Fixed dose')).toEqual({});
  });
});
