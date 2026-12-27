import type {
  MeContextResponse,
  PatientResponse,
  SessionResponse,
  UnitResponse,
} from '../../app/api/generated/types.gen';

export const API = 'http://localhost';

export function session(overrides: Partial<SessionResponse> = {}): SessionResponse {
  return {
    accessToken: 'access-1',
    expiresInSeconds: 900,
    refreshToken: null,
    organizationId: 'org-1',
    unitId: 'unit-1',
    organizations: [{ id: 'org-1', name: 'Clinica Um', slug: 'clinica-um' }],
    ...overrides,
  };
}

export function context(overrides: Partial<MeContextResponse> = {}): MeContextResponse {
  return {
    user: { id: 'user-1', name: 'Ana Admin', email: 'admin@test.com' },
    organization: { id: 'org-1', name: 'Clinica Um', slug: 'clinica-um' },
    activeUnit: { id: 'unit-1', name: 'Centro', isActive: true },
    units: [
      { id: 'unit-1', name: 'Centro', isActive: true },
      { id: 'unit-2', name: 'Bairro', isActive: true },
    ],
    roles: ['admin'],
    permissions: ['units.manage'],
    accountKind: 'team',
    ...overrides,
  };
}

export function unit(overrides: Partial<UnitResponse> = {}): UnitResponse {
  return {
    id: 'unit-1',
    name: 'Centro',
    isActive: true,
    cep: '01001000',
    street: 'Praca da Se',
    number: '1',
    complement: null,
    district: 'Se',
    city: 'Sao Paulo',
    state: 'SP',
    latitude: null,
    longitude: null,
    phone: null,
    whatsApp: null,
    timeZone: 'America/Sao_Paulo',
    specialty: 'dentistry',
    ...overrides,
  };
}

export function patient(overrides: Partial<PatientResponse> = {}): PatientResponse {
  return {
    id: 'p-1',
    fullName: 'Ana Lima',
    socialName: null,
    cpf: '52998224725',
    birthDate: '1990-01-02',
    isMinor: false,
    email: null,
    mobile: '+5511912345678',
    address: null,
    originUnitId: 'unit-1',
    userId: null,
    guardians: [],
    needsGuardian: false,
    ...overrides,
  };
}
