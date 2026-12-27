import type { SelfAppointmentResponse, SelfUnitOption } from '../../api/generated/types.gen';
import { isCancelled } from '../agenda/scheduling-rules';

/** Appointments still ahead (not cancelled, not over), soonest first. */
export function upcoming(
  list: readonly SelfAppointmentResponse[],
  now: Date = new Date(),
): SelfAppointmentResponse[] {
  return list
    .filter((a) => !isCancelled(a.status) && new Date(a.endsAt).getTime() > now.getTime())
    .sort((a, b) => a.startsAt.localeCompare(b.startsAt));
}

/** Everything else, latest first. */
export function past(
  list: readonly SelfAppointmentResponse[],
  now: Date = new Date(),
): SelfAppointmentResponse[] {
  const ahead = new Set(upcoming(list, now).map((a) => a.id));
  return list.filter((a) => !ahead.has(a.id)).sort((a, b) => b.startsAt.localeCompare(a.startsAt));
}

/** The patient may still cancel or reschedule through the app. */
export function isChangeable(a: SelfAppointmentResponse, now: Date = new Date()): boolean {
  return new Date(a.changeableUntil).getTime() >= now.getTime();
}

export interface ServiceChoice {
  id: string;
  name: string;
  durationMinutes: number;
}

/** Distinct services across all units, by name. */
export function serviceChoices(units: readonly SelfUnitOption[]): ServiceChoice[] {
  const map = new Map<string, ServiceChoice>();
  for (const unit of units)
    for (const s of unit.services)
      map.set(s.id, { id: s.id, name: s.name, durationMinutes: Number(s.durationMinutes) });
  return [...map.values()].sort((a, b) => a.name.localeCompare(b.name, 'pt-BR'));
}

export function unitsOffering(
  units: readonly SelfUnitOption[],
  serviceId: string,
): SelfUnitOption[] {
  return units.filter((u) => u.services.some((s) => s.id === serviceId));
}

export function cliniciansFor(
  units: readonly SelfUnitOption[],
  unitId: string,
  serviceId: string,
): { id: string; name: string }[] {
  return (
    units.find((u) => u.id === unitId)?.services.find((s) => s.id === serviceId)?.clinicians ?? []
  );
}

/** i18n key telling what happens next after booking. */
export function bookedKey(status: string): string {
  return status === 'Confirmed'
    ? 'patientScheduling.book.doneConfirmed'
    : 'patientScheduling.book.doneAwaiting';
}

/** Valid range of the minimum notice (hours), same as the back end. */
export const MIN_NOTICE = 0;
export const MAX_NOTICE = 168;

/** "tel:" link target for a stored E.164 number; digits and a leading plus only. */
export function telHref(phone: string): string {
  return `tel:${phone.replace(/[^\d+]/g, '')}`;
}

/** "(27) 3333-4444" for a Brazilian number (E.164 or plain digits); anything else is shown as stored. */
export function formatPhone(phone: string): string {
  const digits = phone.replace(/\D/g, '');
  if (phone.trim().startsWith('+') && !digits.startsWith('55')) return phone;
  const national = digits.length > 11 && digits.startsWith('55') ? digits.slice(2) : digits;
  if (national.length === 10)
    return `(${national.slice(0, 2)}) ${national.slice(2, 6)}-${national.slice(6)}`;
  if (national.length === 11)
    return `(${national.slice(0, 2)}) ${national.slice(2, 7)}-${national.slice(7)}`;
  return phone;
}
