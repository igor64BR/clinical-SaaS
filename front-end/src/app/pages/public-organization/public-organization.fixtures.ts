import type { PublicOrganizationPageResponse } from '../../api/generated/types.gen';

/** Test data for the public page. */
export function publicOrganization(
  over: Partial<PublicOrganizationPageResponse> = {},
): PublicOrganizationPageResponse {
  return {
    name: 'Clínica Sorriso',
    slug: 'sorriso',
    units: [
      {
        id: 'u-1',
        name: 'Unidade Centro',
        street: 'Rua das Flores',
        number: '10',
        complement: null,
        district: 'Centro',
        city: 'Vitória',
        state: 'ES',
        cep: '29000000',
        phone: '2733334444',
        whatsApp: '27999998888',
      },
    ],
    services: [
      { id: 's-1', name: 'Limpeza', durationMinutes: 30 },
      { id: 's-2', name: 'Canal', durationMinutes: '90' },
    ],
    ...over,
  };
}
