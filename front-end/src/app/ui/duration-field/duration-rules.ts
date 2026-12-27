export type DurationUnit = 'hours' | 'days';
export const DURATION_UNITS: readonly DurationUnit[] = ['hours', 'days'];
const HOURS_PER: Record<DurationUnit, number> = { hours: 1, days: 24 };

/** Whole hours shown in the friendliest unit: multiples of a day open in days. */
export function splitHours(hours: number): { amount: number; unit: DurationUnit } {
  return hours > 0 && hours % 24 === 0
    ? { amount: hours / 24, unit: 'days' }
    : { amount: hours, unit: 'hours' };
}

export function toHours(amount: number, unit: DurationUnit): number {
  return amount * HOURS_PER[unit];
}

/** Every amount the unit allows inside [min, max] hours. */
export function amountsFor(unit: DurationUnit, min: number, max: number): number[] {
  const per = HOURS_PER[unit];
  const out: number[] = [];
  for (let a = Math.ceil(min / per); a * per <= max; a++) out.push(a);
  return out;
}

/** Keeps a typed or rolled amount inside the range, converted to hours. */
export function clampHours(amount: number, unit: DurationUnit, min: number, max: number): number {
  const list = amountsFor(unit, min, max);
  if (!list.length) return min;
  const a = Number.isFinite(amount) ? Math.trunc(amount) : list[0];
  return toHours(Math.min(Math.max(a, list[0]), list[list.length - 1]), unit);
}
