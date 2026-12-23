import { FALLBACK_TIME_ZONE } from '../agenda/scheduling-rules';

/** Permission that opens the medical record (the server still decides). */
export const READ_PERMISSION = 'medical-records.read';

export type LoadFailure = 'no-access' | 'not-found' | 'error';

export function failureOf(status: number): LoadFailure {
  if (status === 403) return 'no-access';
  if (status === 404) return 'not-found';
  return 'error';
}

/** "23/12/2026 14:30" in the unit time zone (never the browser zone). */
export function formatDateTime(iso: string, timeZone: string = FALLBACK_TIME_ZONE): string {
  const parts = new Intl.DateTimeFormat('pt-BR', {
    timeZone,
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).formatToParts(new Date(iso));
  const get = (type: string) => parts.find((p) => p.type === type)?.value ?? '';
  return `${get('day')}/${get('month')}/${get('year')} ${get('hour')}:${get('minute')}`;
}

export function canAddAddendum(authorUserId: string, currentUserId: string | undefined): boolean {
  return !!currentUserId && authorUserId === currentUserId;
}

export interface AddendumErrors {
  reason?: string;
  text?: string;
}

export function validateAddendum(reason: string, text: string): AddendumErrors {
  const errors: AddendumErrors = {};
  if (!reason.trim()) errors.reason = 'medicalRecords.addendum.reasonRequired';
  if (!text.trim()) errors.text = 'medicalRecords.addendum.textRequired';
  return errors;
}

export function hasErrors(errors: object): boolean {
  return Object.keys(errors).length > 0;
}
