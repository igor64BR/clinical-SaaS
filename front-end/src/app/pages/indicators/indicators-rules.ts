import type { IndicatorsResponse, PeriodIndicators } from '../../api/generated/types.gen';
import { formatBrl } from '../payments/payments-rules';

export const PERIODS = ['week', 'month', 'quarter', 'semester', 'year', 'custom'] as const;
export type IndicatorPeriod = (typeof PERIODS)[number];

export type MetricKind = 'int' | 'percent' | 'money';
export type MetricKey = Exclude<keyof PeriodIndicators, 'from' | 'to' | 'suppressed'>;

export interface MetricDef {
  readonly key: MetricKey;
  readonly kind: MetricKind;
  /** Part of the bar chart. */
  readonly chart: boolean;
  /** Lower is better (reinforces the variation tone only). */
  readonly inverse: boolean;
}

export const METRICS: readonly MetricDef[] = [
  { key: 'scheduled', kind: 'int', chart: true, inverse: false },
  { key: 'completed', kind: 'int', chart: true, inverse: false },
  { key: 'cancelledByPatient', kind: 'int', chart: true, inverse: true },
  { key: 'cancelledByClinic', kind: 'int', chart: true, inverse: true },
  { key: 'noShows', kind: 'int', chart: true, inverse: true },
  { key: 'occupancyPercent', kind: 'percent', chart: false, inverse: false },
  { key: 'revenueCents', kind: 'money', chart: false, inverse: false },
  { key: 'averageTicketCents', kind: 'money', chart: false, inverse: false },
  { key: 'newPatients', kind: 'int', chart: true, inverse: false },
];

const int = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 0 });
const pct = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 });

/** Formatted value, or null when the API sent none (never a zero stand-in). */
export function formatMetric(def: MetricDef, value: number | string | null): string | null {
  if (value === null || value === undefined) return null;
  const n = Number(value);
  if (def.kind === 'money') return formatBrl(n);
  if (def.kind === 'percent') return `${pct.format(n)}%`;
  return int.format(n);
}

export type Variation =
  | { kind: 'up' | 'down'; percent: number }
  | { kind: 'same' | 'new' | 'none' };

export function variationOf(
  current: number | string | null,
  previous: number | string | null,
): Variation {
  if (current === null || previous === null) return { kind: 'none' };
  const cur = Number(current);
  const prev = Number(previous);
  if (prev === 0) return cur > 0 ? { kind: 'new' } : { kind: 'same' };
  const percent = Math.round((Math.abs(cur - prev) / Math.abs(prev)) * 100);
  if (cur === prev || percent === 0) return { kind: 'same' };
  return { kind: cur > prev ? 'up' : 'down', percent };
}

/** Sign + number; the "novo" / "sem comparacao" words come from i18n. */
export function formatVariation(v: Variation): string {
  if (v.kind === 'up') return `+${v.percent}%`;
  if (v.kind === 'down') return `-${v.percent}%`;
  if (v.kind === 'same') return '=';
  return '';
}

export interface IndicatorFilters {
  period: IndicatorPeriod | string;
  from: string;
  to: string;
  clinicianUserId: string;
  serviceId: string;
}

export interface IndicatorQuery {
  period: string;
  from?: string;
  to?: string;
  clinicianUserId?: string;
  serviceId?: string;
}

export function periodQuery(f: IndicatorFilters): IndicatorQuery {
  const query: IndicatorQuery = { period: f.period };
  if (f.period === 'custom') {
    query.from = f.from;
    query.to = f.to;
  }
  if (f.clinicianUserId) query.clinicianUserId = f.clinicianUserId;
  if (f.serviceId) query.serviceId = f.serviceId;
  return query;
}

/** Metrics the API sent for this response (revenue and ticket are null for the secretary). */
export function visibleMetrics(data: IndicatorsResponse): MetricDef[] {
  // API only suppresses for the admin role (k<5), who may see every metric.
  if (data.current.suppressed) return [...METRICS];
  return METRICS.filter((m) => data.current[m.key] !== null);
}

export function isCustomRangeValid(from: string, to: string): boolean {
  return !!from && !!to && to >= from;
}
