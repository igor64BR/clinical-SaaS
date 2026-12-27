import type { PublicUnitResponse } from '../../api/generated/types.gen';

/** Slugs are stored in lower case; links typed by hand may not be. */
export const normalizeSlug = (raw: string): string => raw.trim().toLowerCase();

type Address = Pick<
  PublicUnitResponse,
  'street' | 'number' | 'complement' | 'district' | 'city' | 'state' | 'cep'
>;

const formatCep = (cep: string): string => {
  const digits = cep.replace(/\D/g, '');
  return digits.length === 8 ? `${digits.slice(0, 5)}-${digits.slice(5)}` : cep;
};

/** "Rua, número[, complemento] - bairro, cidade/UF, CEP 00000-000". */
export function formatAddress(a: Address): string {
  const line = [a.street, a.number, a.complement?.trim()].filter(Boolean).join(', ');
  return `${line} - ${a.district}, ${a.city}/${a.state}, CEP ${formatCep(a.cep)}`;
}

/** 30 -> "30 min", 60 -> "1 h", 90 -> "1 h 30 min". */
export function formatDuration(minutes: number | string): string {
  const total = Math.max(0, Math.round(Number(minutes) || 0));
  const hours = Math.floor(total / 60);
  const rest = total % 60;
  if (hours === 0) return `${rest} min`;
  return rest === 0 ? `${hours} h` : `${hours} h ${rest} min`;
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
