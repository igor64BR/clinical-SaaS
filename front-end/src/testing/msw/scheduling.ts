import type { AppointmentResponse } from '../../app/api/generated/types.gen';

export function appointment(overrides: Partial<AppointmentResponse> = {}): AppointmentResponse {
  return {
    id: 'a-1',
    unitId: 'unit-1',
    clinicianId: 'c-1',
    serviceId: 's-1',
    serviceName: 'Limpeza',
    startsAt: '2026-12-22T12:00:00Z',
    endsAt: '2026-12-22T12:30:00Z',
    status: 'AwaitingConfirmation',
    cancelReason: null,
    patient: { id: 'p-1', fullName: 'Ana Lima', socialName: null, mobile: null },
    ...overrides,
  };
}
