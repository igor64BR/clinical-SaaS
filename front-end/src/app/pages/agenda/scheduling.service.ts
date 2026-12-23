import { Injectable } from '@angular/core';
import {
  getApiSchedulingAppointments,
  getApiSchedulingAppointmentsById,
  getApiSchedulingAvailability,
  getApiCatalogServices,
  getApiSchedulingExceptions,
  getApiSchedulingWorkingHours,
  getApiUnitsById,
  deleteApiSchedulingExceptionsById,
  postApiSchedulingExceptions,
  putApiSchedulingWorkingHours,
  postApiSchedulingAppointments,
  postApiSchedulingAppointmentsByIdCancel,
  postApiSchedulingAppointmentsByIdComplete,
  postApiSchedulingAppointmentsByIdConfirm,
  postApiSchedulingAppointmentsByIdNoShow,
  postApiSchedulingAppointmentsByIdReschedule,
} from '../../api/generated/sdk.gen';
import type {
  AppointmentResponse,
  AvailabilityResponse,
  CreateAppointmentRequest,
  ExceptionRequest,
  ExceptionResponse,
  WorkingHoursResponse,
  WorkingRange,
  ServiceResponse,
} from '../../api/generated/types.gen';
import { Outcome, guarded } from '../patients/patients.service';
import { FALLBACK_TIME_ZONE } from './scheduling-rules';

/** Wraps the generated scheduling client; pages never call it directly. */
@Injectable({ providedIn: 'root' })
export class SchedulingService {
  private readonly zones = new Map<string, string>();

  /** Time zone of the unit (IANA). Falls back to Sao Paulo if the unit cannot be read. */
  async timeZoneOf(unitId: string): Promise<string> {
    const cached = this.zones.get(unitId);
    if (cached) return cached;
    const result = await guarded(() => getApiUnitsById({ path: { id: unitId } }));
    const zone = result.ok && result.data.timeZone ? result.data.timeZone : FALLBACK_TIME_ZONE;
    if (result.ok) this.zones.set(unitId, zone);
    return zone;
  }

  list(
    unitId: string,
    from: string,
    to: string,
    clinicianId?: string | null,
    includeCancelled = false,
  ): Promise<Outcome<AppointmentResponse[]>> {
    return guarded(() =>
      getApiSchedulingAppointments({
        query: {
          unitId,
          from,
          to,
          clinicianId: clinicianId || undefined,
          includeCancelled: includeCancelled || undefined,
        },
      }),
    );
  }

  get(id: string): Promise<Outcome<AppointmentResponse>> {
    return guarded(() => getApiSchedulingAppointmentsById({ path: { id } }));
  }

  /** Active services; the caller picks those enabled for the chosen clinician. */
  async services(): Promise<Outcome<ServiceResponse[]>> {
    const result = await guarded(() => getApiCatalogServices());
    return result.ok ? { ok: true, data: result.data.filter((s) => s.isActive) } : result;
  }

  availability(
    unitId: string,
    clinicianId: string,
    serviceId: string,
    from: string,
    to: string,
  ): Promise<Outcome<AvailabilityResponse>> {
    return guarded(() =>
      getApiSchedulingAvailability({ query: { unitId, clinicianId, serviceId, from, to } }),
    );
  }

  create(body: CreateAppointmentRequest): Promise<Outcome<AppointmentResponse>> {
    return guarded(() => postApiSchedulingAppointments({ body }));
  }

  reschedule(
    id: string,
    startsAt: string,
    clinicianId: string,
  ): Promise<Outcome<AppointmentResponse>> {
    return guarded(() =>
      postApiSchedulingAppointmentsByIdReschedule({
        path: { id },
        body: { startsAt, clinicianId },
      }),
    );
  }

  confirm(id: string): Promise<Outcome<AppointmentResponse>> {
    return guarded(() => postApiSchedulingAppointmentsByIdConfirm({ path: { id } }));
  }

  complete(id: string): Promise<Outcome<AppointmentResponse>> {
    return guarded(() => postApiSchedulingAppointmentsByIdComplete({ path: { id } }));
  }

  noShow(id: string): Promise<Outcome<AppointmentResponse>> {
    return guarded(() => postApiSchedulingAppointmentsByIdNoShow({ path: { id } }));
  }

  cancel(id: string, reason: string): Promise<Outcome<AppointmentResponse>> {
    return guarded(() =>
      postApiSchedulingAppointmentsByIdCancel({
        path: { id },
        body: { cancelledBy: 'clinic', reason },
      }),
    );
  }

  hours(unitId: string, clinicianId: string): Promise<Outcome<WorkingHoursResponse>> {
    return guarded(() => getApiSchedulingWorkingHours({ query: { unitId, clinicianId } }));
  }

  saveHours(
    unitId: string,
    clinicianId: string,
    ranges: WorkingRange[],
  ): Promise<Outcome<WorkingHoursResponse>> {
    return guarded(() => putApiSchedulingWorkingHours({ body: { unitId, clinicianId, ranges } }));
  }

  exceptions(
    unitId: string,
    from: string,
    to: string,
    clinicianId?: string | null,
  ): Promise<Outcome<ExceptionResponse[]>> {
    return guarded(() =>
      getApiSchedulingExceptions({
        query: { unitId, from, to, clinicianId: clinicianId || undefined },
      }),
    );
  }

  createException(body: ExceptionRequest): Promise<Outcome<ExceptionResponse>> {
    return guarded(() => postApiSchedulingExceptions({ body }));
  }

  deleteException(id: string): Promise<Outcome<void>> {
    return guarded(() => deleteApiSchedulingExceptionsById({ path: { id } }));
  }
}

/** True when the 409 means the slot was taken (retry with fresh slots). */
export const isConflict = (outcome: Outcome<unknown>): boolean =>
  !outcome.ok && outcome.status === 409;
