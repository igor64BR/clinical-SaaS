const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
const DAY = 24 * HOUR;
const formatter = new Intl.RelativeTimeFormat('pt-BR', { numeric: 'auto' });
const dateFormatter = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short' });

/** Short pt-BR relative date: "há 5 minutos", "ontem", then the plain date after a week. */
export function relativeTime(iso: string, now: Date = new Date()): string {
  const elapsed = now.getTime() - new Date(iso).getTime();
  if (elapsed < MINUTE) return formatter.format(0, 'second');
  if (elapsed < HOUR) return formatter.format(-Math.floor(elapsed / MINUTE), 'minute');
  if (elapsed < DAY) return formatter.format(-Math.floor(elapsed / HOUR), 'hour');
  if (elapsed < 7 * DAY) return formatter.format(-Math.floor(elapsed / DAY), 'day');
  return dateFormatter.format(new Date(iso));
}

/** Badge text: exact up to 99, then "99+". */
export function badgeLabel(count: number): string {
  return count > 99 ? '99+' : String(count);
}
