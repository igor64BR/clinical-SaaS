import { Injectable } from '@angular/core';
import {
  getApiUnits,
  getApiSchedulingUnitsByUnitIdPolicy,
  putApiSchedulingUnitsByUnitIdPolicy,
} from '../../api/generated/sdk.gen';
import type { UnitPolicyResponse } from '../../api/generated/types.gen';
import { Outcome, guarded } from '../patients/patients.service';

export const SELF_BOOKING_MODES = ['AwaitingConfirmation', 'Confirmed'] as const;
export type SelfBookingMode = (typeof SELF_BOOKING_MODES)[number];

export const MIN_NOTICE_HOURS = 0;
export const MAX_NOTICE_HOURS = 168;

/** True for a whole number of hours inside the range the back end accepts. */
export function isValidNotice(value: unknown): boolean {
  return (
    typeof value === 'number' &&
    Number.isInteger(value) &&
    value >= MIN_NOTICE_HOURS &&
    value <= MAX_NOTICE_HOURS
  );
}

/** Per-unit scheduling policy (RF-AGE-09). Reading needs the unit, writing needs units.manage. */
@Injectable({ providedIn: 'root' })
export class UnitPolicyService {
  /** Units the admin can pick (the ones visible to the account); empty when the list fails. */
  async units(): Promise<{ id: string; name: string }[]> {
    try {
      const { data } = await getApiUnits();
      return (data ?? []).filter((u) => u.isActive).map(({ id, name }) => ({ id, name }));
    } catch {
      return [];
    }
  }

  get(unitId: string): Promise<Outcome<UnitPolicyResponse>> {
    return guarded(() => getApiSchedulingUnitsByUnitIdPolicy({ path: { unitId } }));
  }

  save(
    unitId: string,
    selfBookingMode: SelfBookingMode,
    minNoticeHours: number,
  ): Promise<Outcome<UnitPolicyResponse>> {
    return guarded(() =>
      putApiSchedulingUnitsByUnitIdPolicy({
        path: { unitId },
        body: { selfBookingMode, minNoticeHours },
      }),
    );
  }
}
