import type { PublicUnitResponse } from '../../api/generated/types.gen';

/** Slugs are stored in lower case; links typed by hand may not be. */
export const normalizeSlug = (raw: string): string => raw.trim().toLowerCase();

type Address = Pick<
  PublicUnitResponse,
  'street' | 'number' | 'complement' | 'district' | 'city' | 'state' | 'cep'
>;

export const formatCep = (cep: string): string => {
  const digits = cep.replace(/\D/g, '');
  return digits.length === 8 ? `${digits.slice(0, 5)}-${digits.slice(5)}` : cep;
};

/** "Rua, número[, complemento] - bairro, cidade/UF" (the CEP label comes from i18n). */
export function formatAddress(a: Address): string {
  const line = [a.street, a.number, a.complement?.trim()].filter(Boolean).join(', ');
  return `${line} - ${a.district}, ${a.city}/${a.state}`;
}

/** i18n key (under publicPage) plus params for a duration: 30 -> minutes, 60 -> hours, 90 -> both. */
export interface DurationLabel {
  key: 'duration.minutes' | 'duration.hours' | 'duration.hoursMinutes';
  params: { h: number; m: number };
}

export function formatDuration(minutes: number | string): DurationLabel {
  const total = Math.max(0, Math.round(Number(minutes) || 0));
  const h = Math.floor(total / 60);
  const m = total % 60;
  const key = h === 0 ? 'duration.minutes' : m === 0 ? 'duration.hours' : 'duration.hoursMinutes';
  return { key, params: { h, m } };
}

/** Brazilian number as E.164 digits (55 + DDD + number), or null when it does not look valid. */
function e164(raw: string | null | undefined): string | null {
  let digits = (raw ?? '').replace(/\D/g, '');
  if (digits.length >= 12 && digits.startsWith('55')) digits = digits.slice(2);
  return digits.length === 10 || digits.length === 11 ? `55${digits}` : null;
}

export function telLink(raw: string | null | undefined): string | null {
  const n = e164(raw);
  return n ? `tel:+${n}` : null;
}

export function whatsAppLink(raw: string | null | undefined): string | null {
  const n = e164(raw);
  return n ? `https://wa.me/${n}` : null;
}
