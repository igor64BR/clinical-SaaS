import type {
  PrivacyRequestResponse,
  PrivacyStatusResponse,
} from '../../app/api/generated/types.gen';

export function privacyRequest(
  overrides: Partial<PrivacyRequestResponse> = {},
): PrivacyRequestResponse {
  return {
    id: 'req-1',
    patientId: 'p-1',
    patientName: 'Ana Paula Souza',
    type: 'correction',
    status: 'open',
    details: 'Meu celular mudou.',
    openedAt: '2026-12-20T12:00:00Z',
    dueAt: '2027-01-04T12:00:00Z',
    resolvedAt: null,
    response: null,
    legalBasis: null,
    exportId: null,
    exportExpiresAt: null,
    ...overrides,
  };
}

export function privacyStatus(
  overrides: Partial<PrivacyStatusResponse> = {},
): PrivacyStatusResponse {
  return {
    patientId: 'p-1',
    patientName: 'Ana Paula Souza',
    consentRequired: false,
    termsVersion: '1',
    policyVersion: '1',
    dependents: [],
    ...overrides,
  };
}
