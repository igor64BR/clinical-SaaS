import {
  addDays,
  addMonths,
  availableActions,
  groupByDay,
  isCancelled,
  monthCells,
  parseYmd,
  patientName,
  startOfDayUtc,
  statusTone,
  stepDate,
  timeInZone,
  weekStart,
  windowFor,
  ymdInZone,
  clinicalActions,
  formatDayLong,
  formatDayShort,
  isNow,
} from './scheduling-rules';

const SP = 'America/Sao_Paulo';

describe('RN-01 actions', () => {
  it('offers only valid transitions per status', () => {
    expect(availableActions('AwaitingConfirmation')).toEqual(['confirm', 'reschedule', 'cancel']);
    expect(availableActions('Confirmed')).toEqual(['reschedule', 'cancel', 'complete', 'noShow']);
    expect(availableActions('AwaitingPayment')).toEqual(['cancel']);
  });

  it('offers nothing for final statuses', () => {
    for (const s of ['Completed', 'NoShow', 'CancelledByPatient', 'CancelledByClinic', 'Expired']) {
      expect(availableActions(s)).toEqual([]);
    }
  });

  it('maps tones and cancelled states', () => {
    expect(statusTone('Confirmed')).toBe('success');
    expect(statusTone('Completed')).toBe('info');
    expect(statusTone('NoShow')).toBe('warning');
    expect(statusTone('AwaitingConfirmation')).toBe('neutral');
    expect(isCancelled('CancelledByClinic')).toBe(true);
    expect(isCancelled('Confirmed')).toBe(false);
  });
});

describe('unit time zone', () => {
  it('shows 12:00Z as 09:00 in Sao Paulo regardless of the device', () => {
    expect(timeInZone('2026-12-22T12:00:00Z', SP)).toBe('09:00');
    expect(timeInZone('2026-12-22T12:00:00Z', 'UTC')).toBe('12:00');
  });

  it('assigns the day in the unit zone', () => {
    expect(ymdInZone('2026-12-22T01:30:00Z', SP)).toBe('2026-12-21');
  });

  it('finds midnight of the unit day in UTC', () => {
    expect(startOfDayUtc('2026-12-22', SP)).toBe('2026-12-22T03:00:00.000Z');
    expect(startOfDayUtc('2026-12-22', 'UTC')).toBe('2026-12-22T00:00:00.000Z');
  });

  it('builds windows per view', () => {
    const day = windowFor('dia', '2026-12-22', SP);
    expect([day.from, day.to]).toEqual(['2026-12-22T03:00:00.000Z', '2026-12-23T03:00:00.000Z']);
    const week = windowFor('semana', '2026-12-22', SP);
    expect([week.firstDay, week.lastDay]).toEqual(['2026-12-21', '2026-12-27']);
    const month = windowFor('mes', '2026-12-22', SP);
    expect([month.firstDay, month.lastDay]).toEqual(['2026-12-01', '2026-12-31']);
  });
});

describe('date helpers', () => {
  it('validates yyyy-MM-dd', () => {
    expect(parseYmd('2026-02-30')).toBeNull();
    expect(parseYmd('x')).toBeNull();
    expect(parseYmd('2026-12-22')).toEqual([2026, 12, 22]);
  });

  it('steps and clamps months', () => {
    expect(addDays('2026-12-31', 1)).toBe('2027-01-01');
    expect(addMonths('2026-01-31', 1)).toBe('2026-02-01');
    expect(stepDate('semana', '2026-12-22', -1)).toBe('2026-12-15');
    expect(stepDate('mes', '2026-12-22', 1)).toBe('2027-01-01');
    expect(weekStart('2026-12-27')).toBe('2026-12-21');
  });

  it('pads month cells to Monday', () => {
    const cells = monthCells('2026-12-22');
    expect(cells.filter((c) => c === null)).toHaveLength(1);
    expect(cells.at(-1)).toBe('2026-12-31');
  });

  it('groups by day and prefers the social name', () => {
    const map = groupByDay(
      [{ startsAt: '2026-12-22T12:00:00Z' }, { startsAt: '2026-12-22T15:00:00Z' }],
      SP,
    );
    expect(map.get('2026-12-22')).toHaveLength(2);
    expect(patientName({ fullName: 'Ana Lima', socialName: 'Ani' })).toBe('Ani');
    expect(patientName({ fullName: 'Ana Lima', socialName: null })).toBe('Ana Lima');
  });
});

describe('formatDayShort', () => {
  it('writes weekday and month short, pt-BR', () => {
    expect(formatDayShort('2026-12-23', new Date('2026-12-27T12:00:00Z'))).toBe('Qua, 23 dez');
  });

  it('adds the year only when it is not the current one', () => {
    const now = new Date('2026-12-27T12:00:00Z');
    expect(formatDayShort('2027-01-05', now)).toBe('Ter, 5 jan 2027');
    expect(formatDayShort('2025-03-10', now)).toBe('Seg, 10 mar 2025');
    expect(formatDayShort('2026-01-05', now)).toBe('Seg, 5 jan');
    expect(formatDayLong('2027-01-05', now)).toContain('2027');
    expect(formatDayLong('2026-12-23', now)).not.toContain('2026');
  });
});

describe('isNow', () => {
  const a = { startsAt: '2026-12-23T12:00:00Z', endsAt: '2026-12-23T12:30:00Z' };
  it('is true while the appointment runs', () => {
    expect(isNow(a, new Date('2026-12-23T12:10:00Z'))).toBe(true);
    expect(isNow(a, new Date('2026-12-23T12:00:00Z'))).toBe(true);
  });
  it('is false before and after (end is exclusive)', () => {
    expect(isNow(a, new Date('2026-12-23T11:59:00Z'))).toBe(false);
    expect(isNow(a, new Date('2026-12-23T12:30:00Z'))).toBe(false);
  });
});

describe('clinicalActions', () => {
  it('gives the clinician only no-show and complete', () => {
    expect(clinicalActions('Confirmed')).toEqual(['noShow', 'complete']);
  });
  it('gives nothing before confirmation', () => {
    expect(clinicalActions('AwaitingConfirmation')).toEqual([]);
  });
});
