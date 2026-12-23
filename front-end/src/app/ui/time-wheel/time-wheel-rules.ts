/** Pure model of the time wheel: only free `HH:mm` values exist, nothing else can be picked. */

export function hoursOf(times: readonly string[]): string[] {
  return [...new Set(times.map((t) => t.slice(0, 2)))].sort();
}

export function minutesOf(times: readonly string[], hour: string): string[] {
  return times
    .filter((t) => t.startsWith(`${hour}:`))
    .map((t) => t.slice(3))
    .sort();
}

/** Value after the user moves to `hour`: keeps the minute when it is free there, else the first free one. */
export function withHour(
  times: readonly string[],
  current: string | null,
  hour: string,
): string | null {
  const minutes = minutesOf(times, hour);
  if (!minutes.length) return null;
  const keep = current?.slice(3);
  return `${hour}:${keep && minutes.includes(keep) ? keep : minutes[0]}`;
}

export function withMinute(
  times: readonly string[],
  current: string | null,
  minute: string,
): string | null {
  const hour = current?.slice(0, 2);
  if (!hour) return null;
  const next = `${hour}:${minute}`;
  return times.includes(next) ? next : null;
}

/** Index after a key press, clamped (a wheel does not wrap). `null` when the key is not handled. */
export function stepIndex(key: string, index: number, length: number): number | null {
  const last = length - 1;
  const moves: Record<string, number> = {
    ArrowUp: index - 1,
    ArrowDown: index + 1,
    PageUp: index - 3,
    PageDown: index + 3,
    Home: 0,
    End: last,
  };
  const next = moves[key];
  return next === undefined ? null : Math.min(last, Math.max(0, next));
}
