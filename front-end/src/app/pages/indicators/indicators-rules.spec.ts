import {
  METRICS,
  formatMetric,
  formatVariation,
  periodQuery,
  variationOf,
  type MetricDef,
} from './indicators-rules';

const def = (key: string): MetricDef => METRICS.find((m) => m.key === key)!;

describe('formatMetric', () => {
  it('formats counts as integers', () => {
    expect(formatMetric(def('scheduled'), 1280)).toBe('1.280');
    expect(formatMetric(def('noShows'), '3')).toBe('3');
  });
  it('formats occupancy with one decimal and percent', () => {
    expect(formatMetric(def('occupancyPercent'), 72.46)).toBe('72,5%');
  });
  it('formats revenue as BRL', () => {
    expect(formatMetric(def('revenueCents'), 123456)).toBe('R$ 1.234,56');
  });
  it('returns null for a missing value, never zero', () => {
    expect(formatMetric(def('scheduled'), null)).toBeNull();
  });
});

describe('variationOf / formatVariation', () => {
  it('computes a rising percentage', () => {
    const v = variationOf(112, 100);
    expect(v).toEqual({ kind: 'up', percent: 12 });
    expect(formatVariation(v)).toBe('+12%');
  });
  it('computes a falling percentage', () => {
    const v = variationOf(95, 100);
    expect(v).toEqual({ kind: 'down', percent: 5 });
    expect(formatVariation(v)).toBe('-5%');
  });
  it('is equal when values match', () => {
    const v = variationOf(7, 7);
    expect(v.kind).toBe('same');
    expect(formatVariation(v)).toBe('=');
  });
  it('is new when previous is zero and current positive', () => {
    expect(variationOf(4, 0).kind).toBe('new');
  });
  it('is same when both zero', () => {
    expect(variationOf(0, 0).kind).toBe('same');
  });
  it('is none when a side is missing', () => {
    expect(variationOf(null, 3).kind).toBe('none');
    expect(variationOf(3, null).kind).toBe('none');
  });
});

describe('periodQuery', () => {
  it('maps a preset with filters', () => {
    expect(
      periodQuery({ period: 'month', from: '', to: '', clinicianUserId: 'c1', serviceId: '' }),
    ).toEqual({ period: 'month', clinicianUserId: 'c1' });
  });
  it('adds dates only for custom', () => {
    expect(
      periodQuery({
        period: 'custom',
        from: '2026-12-01',
        to: '2026-12-10',
        clinicianUserId: '',
        serviceId: 's1',
      }),
    ).toEqual({ period: 'custom', from: '2026-12-01', to: '2026-12-10', serviceId: 's1' });
  });
  it('ignores stale dates on a preset', () => {
    expect(
      periodQuery({
        period: 'week',
        from: '2026-12-01',
        to: '2026-12-10',
        clinicianUserId: '',
        serviceId: '',
      }),
    ).toEqual({ period: 'week' });
  });
});
