import type { PlatformAuditItem } from '../../api/generated/types.gen';
import { applyMask } from '../../ui/mask/mask';
import { addDays, parseIso } from '../../ui/date-time-picker/date-utils';

export const REASON_MIN = 10;
export const REASON_MAX = 500;
const SLUG_MAX = 60;
const SLUG_PATTERN = /^(?=.{3,60}$)[a-z0-9]+(-[a-z0-9]+)*$/;

const digitsOf = (value: string) => value.replace(/\D/g, '');

/** Progressive CNPJ mask: 00.000.000/0000-00. */
export const formatCnpj = (value: string): string => applyMask('cnpj', value);

function checkDigit(base: number[]): number {
  const weights =
    base.length === 12
      ? [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]
      : [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
  const sum = base.reduce((acc, n, i) => acc + n * weights[i], 0);
  const rest = sum % 11;
  return rest < 2 ? 0 : 11 - rest;
}

/** 14 digits, not all equal, both check digits correct. */
export function isValidCnpj(value: string): boolean {
  const digits = digitsOf(value);
  if (digits.length !== 14 || /^(\d)\1+$/.test(digits)) return false;
  const numbers = [...digits].map(Number);
  const first = checkDigit(numbers.slice(0, 12));
  const second = checkDigit([...numbers.slice(0, 12), first]);
  return numbers[12] === first && numbers[13] === second;
}

/** Suggests an address slug (a-z0-9 and hyphens) from the organization name. */
export function slugify(name: string): string {
  return name
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, SLUG_MAX)
    .replace(/-+$/g, '');
}

export function isValidSlug(slug: string): boolean {
  return SLUG_PATTERN.test(slug);
}

/** Reason for suspension, reactivation and support access (same bounds as the API). */
export function isValidReason(reason: string): boolean {
  const length = reason.trim().length;
  return length >= REASON_MIN && length <= REASON_MAX;
}

const ACTIONS: readonly (readonly [string, string])[] = [
  ['POST /api/platform/organizations', 'create'],
  ['GET /api/platform/organizations', 'listOrganizations'],
  ['GET /api/platform/organizations/{id}', 'viewOrganization'],
  ['POST /api/platform/organizations/{id}/support', 'support'],
  ['POST /api/platform/organizations/{id}/suspend', 'suspend'],
  ['POST /api/platform/organizations/{id}/reactivate', 'reactivate'],
  ['GET /api/platform/audit', 'viewAudit'],
  ['GET /api/platform/overview', 'viewOverview'],
];

/** i18n key of the readable action. `action` holds "METHOD /route" (platform) or the denied permission. */
export function auditActionKey(kind: string, action: string): string {
  if (kind === 'denied') return 'platformAudit.actions.denied';
  const normalized = action.replace(/\{id(:[a-z]+)?\}/g, '{id}').replace(/\/+$/, '');
  const found = ACTIONS.find(([pattern]) => pattern === normalized);
  return `platformAudit.actions.${found?.[1] ?? 'unknown'}`;
}

export function shortId(id: string): string {
  return id.slice(0, 8);
}

export interface AuditRange {
  from: string | undefined;
  to: string | undefined;
}

/** Inclusive day range (YYYY-MM-DD, local) as the API wants it: from (start) and to (exclusive). */
export function auditRange(from: string | null, to: string | null): AuditRange {
  const start = (iso: string) => {
    const d = parseIso(iso);
    d.setHours(0, 0, 0, 0);
    return d.toISOString();
  };
  return {
    from: from ? start(from) : undefined,
    to: to ? start(addDays(to, 1)) : undefined,
  };
}

/** Mask that replaces anything that could identify a person in free text. */
export const REDACTED = '•••';

const FREE_TEXT_PATTERNS: RegExp[] = [
  /[\w.+-]+@[\w-]+(\.[\w-]+)+/g, // e-mail
  /\d{3}\.?\d{3}\.?\d{3}-?\d{2}/g, // CPF
  /\(?\d{2}\)?\s?9?\d{4}-?\d{4}/g, // phone
  /\d{5,}/g, // record numbers and other long identifiers
];

/**
 * Free text of an audit event (the support/suspension reason) is written by a person and may carry
 * identifiers by mistake. Masks e-mails, CPFs, phones and long digit runs before it reaches the DOM.
 * Only fields known by the contract are ever rendered; unknown payload keys are dropped upstream.
 */
export function sanitizeFreeText(value: string | null | undefined): string {
  if (!value) return '';
  return FREE_TEXT_PATTERNS.reduce(
    (text, pattern) => text.replace(pattern, REDACTED),
    value,
  ).trim();
}

/** Keeps only the contract fields of an audit event: extra payload keys never reach a template. */
export function pickAuditItem(raw: PlatformAuditItem): PlatformAuditItem {
  return {
    id: raw.id,
    kind: raw.kind,
    occurredAt: raw.occurredAt,
    organizationId: raw.organizationId,
    actorUserId: raw.actorUserId,
    action: raw.action,
    reason: raw.reason,
    method: raw.method,
    route: raw.route,
    result: raw.result,
    traceId: raw.traceId,
  };
}
