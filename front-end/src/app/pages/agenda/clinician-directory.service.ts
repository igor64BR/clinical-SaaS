import { Injectable } from '@angular/core';
import { client } from '../../api/generated/client.gen';

export interface ClinicianOption {
  readonly id: string;
  readonly name: string;
}

/**
 * Clinicians of a unit for the agenda filter.
 * Isolated on purpose: `GET /api/scheduling/clinicians?unitId=` (task 0.1) is not in the generated
 * client yet. It goes through the shared generated `client` (auth + base URL) with a local type.
 * When the generated function exists, swap the body of `list`; callers keep `{ id, name }`.
 * A failure yields an empty list (the filter then offers only "all").
 */
@Injectable({ providedIn: 'root' })
export class ClinicianDirectory {
  async list(unitId: string): Promise<ClinicianOption[]> {
    try {
      const result = await client.get<{ 200: ClinicianOption[] }, unknown, false>({
        url: '/api/scheduling/clinicians',
        query: { unitId },
      });
      if (!result.response?.ok || !Array.isArray(result.data)) return [];
      return result.data.map(({ id, name }) => ({ id, name }));
    } catch {
      return [];
    }
  }
}
