import {
  answerEntries,
  canAddAddendum,
  cleanAnswers,
  fieldErrors,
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

describe('anamnesis answers', () => {
  it('keeps only answered fields in the summary, in template order first', () => {
    const answers = {
      allergies: 'Penicillin',
      smoker: false,
      medications: '  ',
      'systemic-conditions': ['hiv'],
      x: [],
    };
    const entries = answerEntries(answers, ['smoker', 'allergies']);
    expect(entries.map((e) => e.key)).toEqual(['smoker', 'allergies', 'systemic-conditions']);
    expect(entries[0].view).toEqual({ kind: 'boolean', value: false });
    expect(answerEntries(null)).toEqual([]);
    expect(answerEntries([1])).toEqual([]);
  });

  it('drops blanks but keeps false when cleaning answers to send', () => {
    expect(cleanAnswers({ a: ' x ', b: '  ', c: [], d: ['o'], e: false, f: null })).toEqual({
      a: 'x',
      d: ['o'],
      e: false,
    });
  });

  it('maps server errors to field keys', () => {
    expect(
      fieldErrors({ 'answers.allergies': ['Must be text.'], alertNote: ['Too long'] }),
    ).toEqual({
      allergies: 'Must be text.',
      alertNote: 'Too long',
    });
  });
});
