import { Injectable } from '@angular/core';
import { getApiPublicOrganizationsBySlug } from '../../api/generated/sdk.gen';
import type { PublicOrganizationPageResponse } from '../../api/generated/types.gen';

export type PublicPageResult =
  | { kind: 'ok'; page: PublicOrganizationPageResponse }
  | { kind: 'not-found' }
  | { kind: 'rate-limited' }
  | { kind: 'error' };

/** Anonymous read of the organization's public page (RF-BUS-01). */
@Injectable({ providedIn: 'root' })
export class PublicOrganizationService {
  async load(slug: string): Promise<PublicPageResult> {
    try {
      const { data, response } = await getApiPublicOrganizationsBySlug({ path: { slug } });
      if (response?.ok && data) return { kind: 'ok', page: data };
      if (response?.status === 404) return { kind: 'not-found' };
      if (response?.status === 429) return { kind: 'rate-limited' };
      return { kind: 'error' };
    } catch {
      return { kind: 'error' };
    }
  }
}
