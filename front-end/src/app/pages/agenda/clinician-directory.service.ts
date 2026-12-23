import { Injectable } from '@angular/core';
import { getApiSchedulingClinicians } from '../../api/generated/sdk.gen';

export interface ClinicianOption {
  readonly id: string;
  readonly name: string;
}

/**
 * Clinicians of a unit for the agenda filter.
 * Wraps `GET /api/scheduling/clinicians?unitId=` (generated client).
 * A failure yields an empty list (the filter then offers only "all").
 */
@Injectable({ providedIn: 'root' })
export class ClinicianDirectory {
  async list(unitId: string): Promise<ClinicianOption[]> {
    try {
      const result = await getApiSchedulingClinicians({ query: { unitId } });
      if (!result.response?.ok || !Array.isArray(result.data)) return [];
      return result.data.map(({ id, name }) => ({ id, name }));
    } catch {
      return [];
    }
  }
}
