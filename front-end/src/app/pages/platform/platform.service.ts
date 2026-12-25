import { Injectable } from '@angular/core';
import {
  getApiPlatformAudit,
  getApiPlatformOrganizations,
  getApiPlatformOrganizationsById,
  getApiPlatformOverview,
  postApiPlatformOrganizations,
  postApiPlatformOrganizationsByIdReactivate,
  postApiPlatformOrganizationsByIdSupport,
  postApiPlatformOrganizationsByIdSuspend,
} from '../../api/generated/sdk.gen';
import type {
  CreatedOrganizationResponse,
  CreateOrganizationRequest,
  PlatformAuditItem,
  PlatformOrganizationItem,
  SupportOrganizationResponse,
} from '../../api/generated/types.gen';
import { guarded, type Outcome } from '../patients/patients.service';

export const PLATFORM_PAGE_SIZE = 20;

export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

export interface PlatformOverview {
  activeOrganizations: number;
  suspendedOrganizations: number;
  activeUsers: number;
  appointmentsThisMonth: number;
  paymentsThisMonth: number;
}

export interface OrganizationQuery {
  search?: string;
  status?: string;
  page: number;
  /** Defaults to 20; the API accepts up to 100. */
  pageSize?: number;
}

export interface AuditQuery {
  organizationId?: string;
  actorUserId?: string;
  kind?: string;
  from?: string;
  to?: string;
  page: number;
}

const num = (value: number | string): number => Number(value);
const or = (value: string | undefined) => (value ? value : undefined);

function mapPage<T>(raw: {
  items: T[];
  page: number | string;
  pageSize: number | string;
  total: number | string;
}): Page<T> {
  return {
    items: raw.items,
    page: num(raw.page),
    pageSize: num(raw.pageSize),
    total: num(raw.total),
  };
}

/**
 * Allowlist projection of an organization: only registry metadata and aggregates
 * reach the screens, whatever extra field the payload may carry (LGPD).
 */
export function pickOrganization(raw: PlatformOrganizationItem): PlatformOrganizationItem {
  return {
    id: raw.id,
    name: raw.name,
    legalName: raw.legalName,
    cnpj: raw.cnpj,
    slug: raw.slug,
    status: raw.status,
    suspendedAt: raw.suspendedAt,
    createdAt: raw.createdAt,
    unitCount: raw.unitCount,
    userCount: raw.userCount,
  };
}

function mapOutcome<A, B>(result: Outcome<A>, map: (data: A) => B): Outcome<B> {
  return result.ok ? { ok: true, data: map(result.data) } : result;
}

/**
 * Wraps the generated /api/platform client; screens never call it directly.
 * Holds no state: the support result lives only in the page that asked for it (D-96).
 */
@Injectable({ providedIn: 'root' })
export class PlatformService {
  async overview(): Promise<Outcome<PlatformOverview>> {
    const result = await guarded(() => getApiPlatformOverview());
    return mapOutcome(result, (raw) => ({
      activeOrganizations: num(raw.activeOrganizations),
      suspendedOrganizations: num(raw.suspendedOrganizations),
      activeUsers: num(raw.activeUsers),
      appointmentsThisMonth: num(raw.appointmentsThisMonth),
      paymentsThisMonth: num(raw.paymentsThisMonth),
    }));
  }

  async listOrganizations(
    query: OrganizationQuery,
  ): Promise<Outcome<Page<PlatformOrganizationItem>>> {
    const result = await guarded(() =>
      getApiPlatformOrganizations({
        query: {
          search: or(query.search?.trim()),
          status: or(query.status),
          page: query.page,
          pageSize: query.pageSize ?? PLATFORM_PAGE_SIZE,
        },
      }),
    );
    return mapOutcome(result, (raw) => {
      const page = mapPage(raw);
      return { ...page, items: page.items.map(pickOrganization) };
    });
  }

  async getOrganization(id: string): Promise<Outcome<PlatformOrganizationItem>> {
    const result = await guarded(() => getApiPlatformOrganizationsById({ path: { id } }));
    return mapOutcome(result, pickOrganization);
  }

  createOrganization(
    body: CreateOrganizationRequest,
  ): Promise<Outcome<CreatedOrganizationResponse>> {
    return guarded(() => postApiPlatformOrganizations({ body }));
  }

  suspend(id: string, reason: string): Promise<Outcome<void>> {
    return guarded(() =>
      postApiPlatformOrganizationsByIdSuspend({ path: { id }, body: { reason } }),
    );
  }

  reactivate(id: string, reason: string): Promise<Outcome<void>> {
    return guarded(() =>
      postApiPlatformOrganizationsByIdReactivate({ path: { id }, body: { reason } }),
    );
  }

  openSupport(id: string, reason: string): Promise<Outcome<SupportOrganizationResponse>> {
    return guarded(() =>
      postApiPlatformOrganizationsByIdSupport({ path: { id }, body: { reason } }),
    );
  }

  async audit(query: AuditQuery): Promise<Outcome<Page<PlatformAuditItem>>> {
    const result = await guarded(() =>
      getApiPlatformAudit({
        query: {
          organizationId: or(query.organizationId),
          actorUserId: or(query.actorUserId),
          kind: or(query.kind),
          from: query.from,
          to: query.to,
          page: query.page,
          pageSize: PLATFORM_PAGE_SIZE,
        },
      }),
    );
    return mapOutcome(result, mapPage);
  }
}
