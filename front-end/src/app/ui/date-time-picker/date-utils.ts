/** Calendar math on ISO strings (YYYY-MM-DD), always local time at noon to dodge DST edges. */
export function parseIso(iso: string): Date {
  const [y, m, d] = iso.split('-').map(Number);
  return new Date(y, m - 1, d, 12);
}

const pad = (n: number) => String(n).padStart(2, '0');

export function toIso(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function todayIso(): string {
  return toIso(new Date());
}

export function addDays(iso: string, days: number): string {
  const d = parseIso(iso);
  d.setDate(d.getDate() + days);
  return toIso(d);
}

/** Shifts by whole months, clamping the day to the target month length. */
export function addMonths(iso: string, months: number): string {
  const d = parseIso(iso);
  const day = d.getDate();
  d.setDate(1);
  d.setMonth(d.getMonth() + months);
  const last = new Date(d.getFullYear(), d.getMonth() + 1, 0).getDate();
  d.setDate(Math.min(day, last));
  return toIso(d);
}

/** Sunday-first start of the week containing `iso`. */
export function startOfWeek(iso: string): string {
  return addDays(iso, -parseIso(iso).getDay());
}

export function endOfWeek(iso: string): string {
  return addDays(startOfWeek(iso), 6);
}

export function daysInMonth(iso: string): number {
  const d = parseIso(iso);
  return new Date(d.getFullYear(), d.getMonth() + 1, 0).getDate();
}

export function formatTime(totalMinutes: number): string {
  return `${pad(Math.floor(totalMinutes / 60))}:${pad(totalMinutes % 60)}`;
}

export function formatDateBr(iso: string): string {
  const [y, m, d] = iso.split('-');
  return `${d}/${m}/${y}`;
}
