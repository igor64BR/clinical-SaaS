import { Injectable } from '@angular/core';
import {
  getApiSchedulingMeAppointments,
  getApiSchedulingMeAvailability,
  getApiSchedulingMeOptions,
  postApiSchedulingMeAppointments,
  postApiSchedulingMeAppointmentsByIdCancel,
  postApiSchedulingMeAppointmentsByIdReschedule,
} from '../../api/generated/sdk.gen';
import type {
  AvailabilityResponse,
  SelfAppointmentResponse,
  SelfBookRequest,
  SelfUnitOption,
} from '../../api/generated/types.gen';

/** Code of the 422 that says the appointment is inside the unit's minimum notice. */
export const NOTICE_CODE = 'self-service-notice';

export type SelfResult<T> =
  | { ok: true; data: T }
  | { ok: false; status: number; code: string | null; unitPhone?: string | null };

interface Raw<T> {
  data?: T;
  error?: unknown;
  response?: Response;
}

async function settle<T>(call: () => Promise<Raw<T>>): Promise<SelfResult<T>> {
  try {
    const result = await call();
    const status = result.response?.status ?? 0;
    if (result.response?.ok) return { ok: true, data: result.data as T };
    const body = result.error as { code?: unknown; unitPhone?: unknown } | undefined;
    return {
      ok: false,
      status,
      code: typeof body?.code === 'string' ? body.code : null,
      unitPhone: typeof body?.unitPhone === 'string' ? body.unitPhone : null,
    };
  } catch {
    return { ok: false, status: 0, code: null };
  }
}

/** True when the patient account has no linked patient record (403). */
export const isUnlinked = (result: SelfResult<unknown>): boolean =>
  !result.ok && (result.status === 403 || result.status === 404);

export const isNotice = (result: SelfResult<unknown>): boolean =>
  !result.ok && result.status === 422 && result.code === NOTICE_CODE;

export const isTaken = (result: SelfResult<unknown>): boolean =>
  !result.ok && result.status === 409;

/** Wraps the patient self scheduling routes (/api/scheduling/me/*). Pages never call the client directly. */
@Injectable({ providedIn: 'root' })
export class PatientSchedulingService {
  options(): Promise<SelfResult<SelfUnitOption[]>> {
    return settle(() => getApiSchedulingMeOptions());
  }

  appointments(): Promise<SelfResult<SelfAppointmentResponse[]>> {
    return settle(() => getApiSchedulingMeAppointments());
  }

  /** Free slots of one local day (yyyy-MM-dd, inclusive). */
  availability(
    unitId: string,
    clinicianId: string,
    serviceId: string,
    day: string,
  ): Promise<SelfResult<AvailabilityResponse>> {
    return settle(() =>
      getApiSchedulingMeAvailability({
        query: { unitId, clinicianId, serviceId, from: day, to: day },
      }),
    );
  }

  book(body: SelfBookRequest): Promise<SelfResult<SelfAppointmentResponse>> {
    return settle(() => postApiSchedulingMeAppointments({ body }));
  }

  cancel(id: string): Promise<SelfResult<SelfAppointmentResponse>> {
    return settle(() => postApiSchedulingMeAppointmentsByIdCancel({ path: { id }, body: null }));
  }

  reschedule(id: string, startsAt: string): Promise<SelfResult<SelfAppointmentResponse>> {
    return settle(() =>
      postApiSchedulingMeAppointmentsByIdReschedule({ path: { id }, body: { startsAt } }),
    );
  }
}
