import { Injectable } from '@angular/core';
import { getApiPublicOrganizationsBySlug } from '../../api/generated/sdk.gen';
import type { PublicOrganizationPageResponse } from '../../api/generated/types.gen';

export type PublicPageResult =
  | { kind: 'ok'; page: PublicOrganizationPageResponse }
  | { kind: 'not-found' }
  | { kind: 'failed' };

/** Anonymous read of the organization's public page (RF-BUS-01). */
@Injectable({ providedIn: 'root' })
export class PublicBusinessService {
  async load(slug: string): Promise<PublicPageResult> {
    try {
      const { data, response } = await getApiPublicOrganizationsBySlug({ path: { slug } });
      if (response?.ok && data) return { kind: 'ok', page: data };
      return response?.status === 404 ? { kind: 'not-found' } : { kind: 'failed' };
    } catch {
      return { kind: 'failed' };
    }
  }
}
