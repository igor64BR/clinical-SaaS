/** Formats up to four digits of `value` progressively as `HH:mm`. */
export function maskTime(value: string): string {
  const d = value.replace(/\D/g, '').slice(0, 4);
  return d.length > 2 ? `${d.slice(0, 2)}:${d.slice(2)}` : d;
}

/** Free times that start with what was typed (digits only, so `9` and `09` both match 09:xx). */
export function matchTimes(times: string[], typed: string): string[] {
  const digits = typed.replace(/\D/g, '');
  if (!digits) return times;
  return times.filter((t) => {
    const full = t.replace(':', '');
    return full.startsWith(digits) || (digits.length === 1 && full.startsWith(`0${digits}`));
  });
}
