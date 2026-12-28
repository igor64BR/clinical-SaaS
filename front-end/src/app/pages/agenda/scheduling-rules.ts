import type { StatusTone } from '../../ui/status-tone';

export type CalendarView = 'dia' | 'semana' | 'mes';
export const VIEWS: readonly CalendarView[] = ['dia', 'semana', 'mes'];
export const FALLBACK_TIME_ZONE = 'America/Sao_Paulo';

/** RN-01 statuses as the API sends them (enum names). */
export type AppointmentAction = 'confirm' | 'reschedule' | 'cancel' | 'complete' | 'noShow';

const CANCELLED = ['CancelledByPatient', 'CancelledByClinic', 'Expired'];

export function isCancelled(status: string): boolean {
  return CANCELLED.includes(status);
}

/** Only the transitions RN-01 allows for staff. The server still validates (409). */
export function availableActions(status: string): AppointmentAction[] {
  switch (status) {
    case 'AwaitingPayment':
      return ['cancel'];
    case 'AwaitingConfirmation':
      return ['confirm', 'reschedule', 'cancel'];
    case 'Confirmed':
      return ['reschedule', 'cancel', 'complete', 'noShow'];
    default:
      return [];
  }
}

/** Clinical actions on the day (RF-AGE-14): only a confirmed appointment can be completed or marked as no-show. */
export function clinicalActions(status: string): AppointmentAction[] {
  const allowed = availableActions(status);
  return (['noShow', 'complete'] as const).filter((a) => allowed.includes(a));
}

/** True while the appointment is running; end is exclusive. */
export function isNow(a: { startsAt: string; endsAt: string }, now: Date = new Date()): boolean {
  const t = now.getTime();
  return t >= new Date(a.startsAt).getTime() && t < new Date(a.endsAt).getTime();
}

export function statusTone(status: string): StatusTone {
  switch (status) {
    case 'Confirmed':
      return 'success';
    case 'Completed':
      return 'info';
    case 'NoShow':
      return 'warning';
    default:
      return 'neutral';
  }
}

export function statusKey(status: string): string {
  return `agenda.status.${status}`;
}

const pad = (n: number) => String(n).padStart(2, '0');

/** Parses yyyy-MM-dd; null when malformed or not a real date. */
export function parseYmd(value: string | null | undefined): [number, number, number] | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value ?? '');
  if (!m) return null;
  const [y, mo, d] = [Number(m[1]), Number(m[2]), Number(m[3])];
  const date = new Date(Date.UTC(y, mo - 1, d));
  return date.getUTCFullYear() === y && date.getUTCMonth() === mo - 1 && date.getUTCDate() === d
    ? [y, mo, d]
    : null;
}

const toYmd = (date: Date) =>
  `${date.getUTCFullYear()}-${pad(date.getUTCMonth() + 1)}-${pad(date.getUTCDate())}`;

export function addDays(ymd: string, days: number): string {
  const [y, m, d] = parseYmd(ymd)!;
  return toYmd(new Date(Date.UTC(y, m - 1, d + days)));
}

export function addMonths(ymd: string, months: number): string {
  const [y, m] = parseYmd(ymd)!;
  return toYmd(new Date(Date.UTC(y, m - 1 + months, 1)));
}

/** Monday of the week that holds `ymd`. */
export function weekStart(ymd: string): string {
  const [y, m, d] = parseYmd(ymd)!;
  const weekday = new Date(Date.UTC(y, m - 1, d)).getUTCDay();
  return addDays(ymd, -((weekday + 6) % 7));
}

export function monthStart(ymd: string): string {
  return `${ymd.slice(0, 7)}-01`;
}

/** Calendar date of an instant in the unit time zone (never the device one). */
export function ymdInZone(iso: string, timeZone: string): string {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(new Date(iso));
  return parts;
}

export function timeInZone(iso: string, timeZone: string): string {
  return new Intl.DateTimeFormat('pt-BR', {
    timeZone,
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).format(new Date(iso));
}

function offsetMs(instant: number, timeZone: string): number {
  const p = Object.fromEntries(
    new Intl.DateTimeFormat('en-US', {
      timeZone,
      hourCycle: 'h23',
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
    })
      .formatToParts(new Date(instant))
      .map((x) => [x.type, x.value]),
  );
  const asUtc = Date.UTC(
    +p['year'],
    +p['month'] - 1,
    +p['day'],
    +p['hour'],
    +p['minute'],
    +p['second'],
  );
  return asUtc - Math.floor(instant / 1000) * 1000;
}

/** UTC instant (ISO) of midnight of `ymd` in the unit time zone. */
export function startOfDayUtc(ymd: string, timeZone: string): string {
  const [y, m, d] = parseYmd(ymd)!;
  const guess = Date.UTC(y, m - 1, d);
  let result = guess - offsetMs(guess, timeZone);
  result = guess - offsetMs(result, timeZone);
  return new Date(result).toISOString();
}

export interface DateWindow {
  readonly from: string;
  readonly to: string;
  /** First and last calendar day shown (inclusive). */
  readonly firstDay: string;
  readonly lastDay: string;
}

/** Query window [from, to) in UTC for the visible days of a view. */
export function windowFor(view: CalendarView, ymd: string, timeZone: string): DateWindow {
  const firstDay = view === 'dia' ? ymd : view === 'semana' ? weekStart(ymd) : monthStart(ymd);
  const lastDay =
    view === 'dia'
      ? ymd
      : view === 'semana'
        ? addDays(firstDay, 6)
        : addDays(addMonths(ymd, 1), -1);
  return {
    firstDay,
    lastDay,
    from: startOfDayUtc(firstDay, timeZone),
    to: startOfDayUtc(addDays(lastDay, 1), timeZone),
  };
}

export function stepDate(view: CalendarView, ymd: string, direction: 1 | -1): string {
  if (view === 'dia') return addDays(ymd, direction);
  if (view === 'semana') return addDays(ymd, 7 * direction);
  return addMonths(ymd, direction);
}

export function daysBetween(first: string, last: string): string[] {
  const days: string[] = [];
  for (let d = first; d <= last; d = addDays(d, 1)) days.push(d);
  return days;
}

/** Day of month grid cells (Monday first), padded with leading blanks. */
export function monthCells(ymd: string): (string | null)[] {
  const first = monthStart(ymd);
  const lead = (new Date(`${first}T00:00:00Z`).getUTCDay() + 6) % 7;
  const days = daysBetween(first, addDays(addMonths(first, 1), -1));
  return [...Array<null>(lead).fill(null), ...days];
}

export function todayInZone(timeZone: string, now: Date = new Date()): string {
  return ymdInZone(now.toISOString(), timeZone);
}

/** Groups items by their day in the unit time zone. */
export function groupByDay<T extends { startsAt: string }>(
  items: readonly T[],
  timeZone: string,
): Map<string, T[]> {
  const map = new Map<string, T[]>();
  for (const item of items) {
    const key = ymdInZone(item.startsAt, timeZone);
    map.set(key, [...(map.get(key) ?? []), item]);
  }
  return map;
}

/** True when the day is not in the current year, so the year is worth showing. */
function otherYear(ymd: string, now: Date): boolean {
  return Number(ymd.slice(0, 4)) !== now.getFullYear();
}

/** "quarta-feira, 23 de dezembro"; the year is added only when it is not the current one. */
export function formatDayLong(ymd: string, now: Date = new Date()): string {
  return new Intl.DateTimeFormat('pt-BR', {
    timeZone: 'UTC',
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    ...(otherYear(ymd, now) ? { year: 'numeric' } : {}),
  }).format(new Date(`${ymd}T00:00:00Z`));
}

/** "Qua, 23 dez"; "Qua, 23 dez 2027" when the year is not the current one. */
export function formatDayShort(ymd: string, now: Date = new Date()): string {
  const parts = new Intl.DateTimeFormat('pt-BR', {
    timeZone: 'UTC',
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    ...(otherYear(ymd, now) ? { year: 'numeric' } : {}),
  }).formatToParts(new Date(`${ymd}T00:00:00Z`));
  const get = (type: string) => (parts.find((x) => x.type === type)?.value ?? '').replace('.', '');
  const weekday = get('weekday');
  const year = get('year');
  return `${weekday.charAt(0).toUpperCase()}${weekday.slice(1)}, ${get('day')} ${get('month')}${year ? ` ${year}` : ''}`;
}

export function formatMonth(ymd: string): string {
  return new Intl.DateTimeFormat('pt-BR', {
    timeZone: 'UTC',
    month: 'long',
    year: 'numeric',
  }).format(new Date(`${ymd}T00:00:00Z`));
}

export function formatWeekday(ymd: string): string {
  return new Intl.DateTimeFormat('pt-BR', { timeZone: 'UTC', weekday: 'short' }).format(
    new Date(`${ymd}T00:00:00Z`),
  );
}

export function patientName(p: { fullName: string | null; socialName: string | null }): string {
  return p.socialName?.trim() ? p.socialName : (p.fullName ?? '');
}
