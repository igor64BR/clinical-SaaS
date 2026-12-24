import type { StatusTone } from '../../ui/status-tone';
import { addDays, parseYmd, startOfDayUtc } from '../agenda/scheduling-rules';

export const PAYMENT_METHODS = ['cash', 'pix_offline', 'card_machine_credit', 'card_machine_debit'];
export const MAX_LEDGER_DAYS = 31;
export type PeriodPreset = 'today' | 'yesterday' | 'week' | 'custom';

const brl = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

export function formatBrl(cents: number | string): string {
  return brl.format(Number(cents) / 100).replace(/\u00a0/g, ' ');
}

/** Progressive BRL mask over typed digits: "1234" -> "12,34". No currency symbol. */
export function maskBrl(raw: string): string {
  const digits = raw.replace(/\D/g, '').replace(/^0+/, '');
  if (!digits) return '';
  const padded = digits.padStart(3, '0');
  const int = padded.slice(0, -2).replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return `${int},${padded.slice(-2)}`;
}

export function centsToMasked(cents: number | string): string {
  return maskBrl(String(Math.round(Number(cents))));
}

export function parseBrlCents(masked: string): number {
  return Number(masked.replace(/\D/g, '') || 0);
}

export function statusKey(status: string): string {
  return `payments.status.${status}`;
}

const TONES: Record<string, StatusTone> = {
  pending: 'warning',
  partially_paid: 'info',
  paid: 'success',
  partially_refunded: 'info',
  refunded: 'neutral',
};

export function statusTone(status: string): StatusTone {
  return TONES[status] ?? 'neutral';
}

export function methodKey(method: string): string {
  return `payments.method.${method}`;
}

export interface Period {
  readonly from: string;
  readonly to: string;
}

/** Inclusive days -> [from, to) UTC window in the unit time zone. `null` when above 31 days or reversed. */
export function windowOf(
  first: string,
  last: string,
  zone: string,
): Period | 'tooLong' | 'invalid' {
  if (!parseYmd(first) || !parseYmd(last) || last < first) return 'invalid';
  if (addDays(first, MAX_LEDGER_DAYS - 1) < last) return 'tooLong';
  return { from: startOfDayUtc(first, zone), to: startOfDayUtc(addDays(last, 1), zone) };
}

export function presetDays(
  preset: Exclude<PeriodPreset, 'custom'>,
  today: string,
): [string, string] {
  if (preset === 'today') return [today, today];
  if (preset === 'yesterday') return [addDays(today, -1), addDays(today, -1)];
  return [addDays(today, -6), today];
}
