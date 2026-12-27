import type { ProfessionalRegistryMemberResponse } from '../../app/api/generated/types.gen';

export function registryMember(
  overrides: Partial<ProfessionalRegistryMemberResponse> = {},
): ProfessionalRegistryMemberResponse {
  return {
    userId: 'u-1',
    fullName: 'Dra. Camila Rocha',
    role: 'clinician',
    council: 'CRO',
    number: '12345',
    uf: 'ES',
    status: 'pending',
    validatedAt: null,
    inactivatedAt: null,
    updatedAt: null,
    ...overrides,
  };
}
