import { applyMask } from '../../ui/mask/mask';

const ADULT_AGE = 18;
const OLDEST_BIRTH_YEAR = 1900;

/** Parses `yyyy-MM-dd` or `dd/mm/aaaa` without timezone shifts. */
function parseDate(value: string): { y: number; m: number; d: number } | null {
  const iso = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  if (iso) return { y: +iso[1], m: +iso[2], d: +iso[3] };
  const br = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value);
  return br ? { y: +br[3], m: +br[2], d: +br[1] } : null;
}

/** `dd/mm/aaaa` (form input) to `yyyy-MM-dd` (API); unreadable input is returned unchanged. */
export function brDateToIso(value: string): string {
  const br = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value);
  return br ? `${br[3]}-${br[2]}-${br[1]}` : value;
}

/** `yyyy-MM-dd` (API) to `dd/mm/aaaa` (form input). */
export function isoDateToBr(value: string): string {
  const iso = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  return iso ? `${iso[3]}/${iso[2]}/${iso[1]}` : value;
}

/** Full years between `birthDate` (yyyy-MM-dd) and `today`; null when the date is unreadable. */
export function ageOn(birthDate: string, today: Date = new Date()): number | null {
  const birth = parseDate(birthDate);
  if (!birth) return null;
  let age = today.getFullYear() - birth.y;
  const beforeBirthday =
    today.getMonth() + 1 < birth.m ||
    (today.getMonth() + 1 === birth.m && today.getDate() < birth.d);
  if (beforeBirthday) age--;
  return age;
}

/** Same rule as the back end (under 18). Only used to show the guardian block early. */
export function isMinorBirth(birthDate: string, today: Date = new Date()): boolean {
  const age = ageOn(birthDate, today);
  return age !== null && age >= 0 && age < ADULT_AGE;
}

/** Past date, not older than 1900 (mirrors PatientRequestValidator). */
export function isValidBirthDate(birthDate: string, today: Date = new Date()): boolean {
  const birth = parseDate(birthDate);
  if (!birth || birth.y < OLDEST_BIRTH_YEAR) return false;
  const date = new Date(birth.y, birth.m - 1, birth.d);
  if (date.getMonth() !== birth.m - 1 || date.getDate() !== birth.d) return false;
  const end = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  return date <= end;
}

export function isValidCpf(value: string): boolean {
  const digits = value.replace(/\D/g, '');
  if (digits.length !== 11 || /^(\d)\1{10}$/.test(digits)) return false;
  const check = (length: number): number => {
    let sum = 0;
    for (let i = 0; i < length; i++) sum += +digits[i] * (length + 1 - i);
    const rest = (sum * 10) % 11;
    return rest === 10 ? 0 : rest;
  };
  return check(9) === +digits[9] && check(10) === +digits[10];
}

/** Brazilian mobile typed with or without mask: 10-11 digits, or an international number with `+`. */
export function isValidMobile(value: string): boolean {
  const trimmed = value.trim();
  if (/[^\d+()\-\s]/.test(trimmed)) return false;
  const digits = trimmed.replace(/\D/g, '');
  if (trimmed.startsWith('+'))
    return digits.length >= 8 && digits.length <= 15 && digits[0] !== '0';
  return (digits.length === 10 || digits.length === 11) && digits[0] !== '0';
}

export function displayName(patient: { fullName: string; socialName: string | null }): string {
  return patient.socialName?.trim() ? patient.socialName : patient.fullName;
}

/** dd/MM/yyyy from yyyy-MM-dd. */
export function formatBirthDate(iso: string): string {
  const date = parseDate(iso);
  return date
    ? `${String(date.d).padStart(2, '0')}/${String(date.m).padStart(2, '0')}/${date.y}`
    : iso;
}

export function formatCpf(cpf: string): string {
  return applyMask('cpf', cpf);
}

/** Masks a national number; other international numbers stay as stored. */
export function formatMobile(mobile: string): string {
  const digits = mobile.replace(/\D/g, '');
  if (mobile.startsWith('+55') && (digits.length === 12 || digits.length === 13)) {
    return applyMask('phone', digits.slice(2));
  }
  return mobile;
}

/** Value for the masked input when editing. */
export function mobileToInput(mobile: string): string {
  const formatted = formatMobile(mobile);
  return formatted.startsWith('+') ? mobile : formatted;
}

export function telHref(mobile: string): string {
  return `tel:+${mobile.replace(/\D/g, '')}`;
}

/** wa.me link without prefilled text (nothing clinical or personal in the URL). */
export function whatsAppHref(mobile: string): string {
  return `https://wa.me/${mobile.replace(/\D/g, '')}`;
}
