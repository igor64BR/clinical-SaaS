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

/** One anamnesis answer as display tokens: booleans and options are translated by the view. */
export type AnswerView =
  | { kind: 'text'; text: string }
  | { kind: 'boolean'; value: boolean }
  | { kind: 'options'; options: string[] };

/** Answered fields only, in template order when given, otherwise in stored order. */
export function answerEntries(
  answers: unknown,
  order: readonly string[] = [],
): { key: string; view: AnswerView }[] {
  if (!answers || typeof answers !== 'object' || Array.isArray(answers)) return [];
  const map = answers as Record<string, unknown>;
  const keys = [
    ...order.filter((k) => k in map),
    ...Object.keys(map).filter((k) => !order.includes(k)),
  ];
  const entries: { key: string; view: AnswerView }[] = [];
  for (const key of keys) {
    const value = map[key];
    if (typeof value === 'boolean') entries.push({ key, view: { kind: 'boolean', value } });
    else if (typeof value === 'string' && value.trim())
      entries.push({ key, view: { kind: 'text', text: value.trim() } });
    else if (Array.isArray(value) && value.length)
      entries.push({ key, view: { kind: 'options', options: value.map(String) } });
  }
  return entries;
}

export type AnswerMap = Record<string, unknown>;

/** Answers to send: blank text and empty lists are dropped; false and true are kept. */
export function cleanAnswers(answers: AnswerMap): AnswerMap {
  const clean: AnswerMap = {};
  for (const [key, value] of Object.entries(answers)) {
    if (
      typeof value === 'string' ? value.trim() : Array.isArray(value) ? value.length : value != null
    )
      clean[key] = typeof value === 'string' ? value.trim() : value;
  }
  return clean;
}

/** Field errors from a 400 (`answers.<key>` and `alertNote`), keyed by field. */
export function fieldErrors(errors: Record<string, string[]>): Record<string, string> {
  return Object.fromEntries(
    Object.entries(errors).map(([key, [message]]) => [
      key.replace(/^answers\./, ''),
      message ?? '',
    ]),
  );
}
