import type { ExceptionResponse, WorkingRange } from '../../api/generated/types.gen';

/** Display order of the week: Monday first; values follow the API (0 = Sunday). */
export const WEEK_ORDER: readonly number[] = [1, 2, 3, 4, 5, 6, 0];

export const MAX_RANGES = 28;

export interface HoursRow {
  /** Local id, only for list tracking. */
  readonly key: number;
  readonly day: number;
  readonly start: string;
  readonly end: string;
}

export type RowIssue = 'incomplete' | 'order' | 'overlap';

/** `07:30:00` and `07:30` both become `07:30`. */
export function normalizeTime(value: string | null | undefined): string {
  return (value ?? '').slice(0, 5);
}

export function toRows(ranges: readonly WorkingRange[]): HoursRow[] {
  return ranges
    .map((r) => ({
      day: Number(r.dayOfWeek),
      start: normalizeTime(r.start),
      end: normalizeTime(r.end),
    }))
    .sort((a, b) => weekIndex(a.day) - weekIndex(b.day) || a.start.localeCompare(b.start))
    .map((r, key) => ({ key, ...r }));
}

export function toRanges(rows: readonly HoursRow[]): WorkingRange[] {
  return rows.map((r) => ({ dayOfWeek: r.day, start: r.start, end: r.end }));
}

function weekIndex(day: number): number {
  return WEEK_ORDER.indexOf(day);
}

/** First problem of each invalid row (key -> issue). Empty map means the week can be saved. */
export function validateRows(rows: readonly HoursRow[]): Map<number, RowIssue> {
  const issues = new Map<number, RowIssue>();
  for (const row of rows) {
    if (!row.start || !row.end) issues.set(row.key, 'incomplete');
    else if (row.end <= row.start) issues.set(row.key, 'order');
  }
  for (const day of WEEK_ORDER) {
    const sorted = rows
      .filter((r) => r.day === day && !issues.has(r.key))
      .sort((a, b) => a.start.localeCompare(b.start));
    for (let i = 1; i < sorted.length; i++) {
      if (sorted[i].start < sorted[i - 1].end) issues.set(sorted[i].key, 'overlap');
    }
  }
  return issues;
}

/** Admin edits any clinician; a clinician with write edits only the own; anyone else reads. */
export function canEditHours(
  permissions: { has(permission: string): boolean },
  userId: string | null,
  clinicianId: string | null,
): boolean {
  if (!clinicianId) return false;
  if (permissions.has('scheduling.manage-hours')) return true;
  return permissions.has('scheduling.write') && userId === clinicianId;
}

/** A unit-wide exception (no clinician) is admin only. */
export function canDeleteException(
  permissions: { has(permission: string): boolean },
  userId: string | null,
  exception: Pick<ExceptionResponse, 'clinicianId'>,
): boolean {
  return (
    canEditHours(permissions, userId, exception.clinicianId) ||
    (exception.clinicianId === null && permissions.has('scheduling.manage-hours'))
  );
}
