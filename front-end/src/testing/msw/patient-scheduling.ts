import type {
  AvailabilityResponse,
  SelfAppointmentResponse,
} from '../../app/api/generated/types.gen';

export function selfAppointment(
  over: Partial<SelfAppointmentResponse> = {},
): SelfAppointmentResponse {
  return {
    id: 'a-1',
    unitId: 'unit-1',
    clinicianId: 'c-1',
    clinicianName: 'Dra. Bia',
    serviceId: 's-1',
    serviceName: 'Limpeza',
    startsAt: '2026-12-30T12:00:00Z',
    endsAt: '2026-12-30T12:30:00Z',
    status: 'AwaitingConfirmation',
    changeableUntil: '2026-12-29T12:00:00Z',
    ...over,
  };
}

export function availability(startsAt: string): AvailabilityResponse {
  return {
    unitId: 'u-1',
    clinicianId: 'c-1',
    serviceId: 's-1',
    durationMinutes: 30,
    timeZone: 'America/Sao_Paulo',
    slots: [{ startsAt, endsAt: startsAt }],
  };
}
