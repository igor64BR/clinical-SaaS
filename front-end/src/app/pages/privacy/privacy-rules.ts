import type { PrivacyRequestResponse } from '../../api/generated/types.gen';

export type RequestType = 'export' | 'correction' | 'erasure';
export type RequestStatus = 'open' | 'done' | 'rejected';

export const REQUEST_TYPES: readonly RequestType[] = ['export', 'correction', 'erasure'];
/** Minimum length of a free-text justification (correction details, reject reason). */
export const TEXT_MIN = 10;
export const TEXT_MAX = 2000;
/** A deadline this close (in days) or already past gets highlighted. */
export const DUE_SOON_DAYS = 3;
const DAY_MS = 86_400_000;

export type DueState = 'overdue' | 'soon' | 'ok' | 'closed';
export type ExportState = 'ready' | 'expired' | 'none';

export function isOpen(request: Pick<PrivacyRequestResponse, 'status'>): boolean {
  return request.status === 'open';
}

/** True when an open request of the type exists: the matching button stays disabled. */
export function hasOpenOfType(
  requests: readonly PrivacyRequestResponse[],
  type: RequestType,
): boolean {
  return requests.some((r) => r.type === type && isOpen(r));
}

export function isValidText(text: string, min = TEXT_MIN): boolean {
  const length = text.trim().length;
  return length >= min && length <= TEXT_MAX;
}

/** Whole days from now to the deadline (negative once past). */
export function daysLeft(dueAt: string, now: Date): number {
  return Math.ceil((new Date(dueAt).getTime() - now.getTime()) / DAY_MS);
}

export function dueState(request: PrivacyRequestResponse, now: Date): DueState {
  if (!isOpen(request)) return 'closed';
  const left = daysLeft(request.dueAt, now);
  if (left < 0) return 'overdue';
  return left <= DUE_SOON_DAYS ? 'soon' : 'ok';
}

/** A finished export has a download while the file lives; after that the holder asks again. */
export function exportState(request: PrivacyRequestResponse, now: Date): ExportState {
  if (request.type !== 'export' || request.status !== 'done' || !request.exportId) return 'none';
  if (!request.exportExpiresAt) return 'ready';
  return new Date(request.exportExpiresAt).getTime() > now.getTime() ? 'ready' : 'expired';
}

export function exportFileName(now: Date): string {
  return `meus-dados-${now.toISOString().slice(0, 10)}.json`;
}

function normalizeName(value: string): string {
  return value.trim().replace(/\s+/g, ' ').toLocaleLowerCase('pt-BR');
}

/** Erasure confirmation: the typed text has to equal the patient name (case and extra spaces ignored). */
export function nameMatches(typed: string, name: string): boolean {
  const wanted = normalizeName(name);
  return wanted.length > 0 && normalizeName(typed) === wanted;
}

export function formatDate(iso: string): string {
  return new Date(iso).toLocaleDateString('pt-BR');
}

export function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' });
}

export function statusTone(status: string): 'warning' | 'success' | 'neutral' {
  if (status === 'open') return 'warning';
  return status === 'done' ? 'success' : 'neutral';
}
