import type { ChargeResponse } from '../../app/api/generated/types.gen';

export function charge(overrides: Partial<ChargeResponse> = {}): ChargeResponse {
  return {
    id: 'c-1',
    appointmentId: 'a-1',
    patientId: 'p-1',
    serviceName: 'Limpeza',
    currency: 'BRL',
    amountCents: 20000,
    paidCents: 0,
    refundedCents: 0,
    balanceCents: 20000,
    status: 'pending',
    createdAt: '2026-12-22T12:00:00Z',
    payments: [],
    ...overrides,
  };
}
