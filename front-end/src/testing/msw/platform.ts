import type {
  PlatformAuditItem,
  PlatformOrganizationItem,
  PlatformOverviewResponse,
  SupportOrganizationResponse,
} from '../../app/api/generated/types.gen';

export function orgItem(
  overrides: Partial<PlatformOrganizationItem> = {},
): PlatformOrganizationItem {
  return {
    id: 'org-1',
    name: 'Clínica Sorriso Vivo',
    legalName: 'Sorriso Vivo Odontologia LTDA',
    cnpj: '11222333000181',
    slug: 'sorriso-vivo',
    status: 'active',
    suspendedAt: null,
    createdAt: '2026-02-10T12:00:00Z',
    unitCount: 2,
    userCount: 7,
    ...overrides,
  };
}

export function overview(
  overrides: Partial<PlatformOverviewResponse> = {},
): PlatformOverviewResponse {
  return {
    activeOrganizations: 4,
    suspendedOrganizations: 1,
    activeUsers: 23,
    appointmentsThisMonth: 310,
    paymentsThisMonth: 128,
    ...overrides,
  };
}

export function auditItem(overrides: Partial<PlatformAuditItem> = {}): PlatformAuditItem {
  return {
    id: 'ev-1',
    kind: 'platform',
    occurredAt: '2026-03-10T15:30:00Z',
    organizationId: 'org-1',
    actorUserId: '0198a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b',
    action: 'POST /api/platform/organizations/{id:guid}/suspend',
    reason: 'Inadimplência há 60 dias',
    method: 'POST',
    route: '/api/platform/organizations/{id:guid}/suspend',
    result: 'success',
    traceId: null,
    ...overrides,
  };
}

export function support(
  overrides: Partial<SupportOrganizationResponse> = {},
): SupportOrganizationResponse {
  return {
    organization: orgItem(),
    units: [{ id: 'u-1', name: 'Unidade Centro', isActive: true }],
    team: [
      {
        userId: 'user-9',
        fullName: 'Marina Duarte',
        email: 'marina@sorrisovivo.test',
        unitId: 'u-1',
        role: 'admin',
      },
    ],
    ...overrides,
  };
}
