import { Injectable, signal } from '@angular/core';
import {
  deleteApiMeAccountLink,
  deleteApiPatientsByIdAccountLink,
  deleteApiPatientsByIdGuardiansByGuardianId,
  getApiPatientsByIdAccountLink,
  postApiMeAccountLinkConfirm,
  postApiPatientsByIdAccountLink,
  getApiPatients,
  getApiPatientsById,
  postApiPatients,
  postApiPatientsByIdGuardians,
  postApiPatientsByIdGuardiansByGuardianIdVerify,
  putApiPatientsById,
  putApiPatientsByIdDocument,
} from '../../api/generated/sdk.gen';
import type {
  AccountLinkConfirmResponse,
  AccountLinkResponse,
  GuardianshipResponse,
  PatientPage,
  PatientRequest,
  PatientResponse,
  PatientSummary,
  PatientUpdateRequest,
} from '../../api/generated/types.gen';

export type Outcome<T> =
  | { ok: true; data: T }
  | { ok: false; status: number; errors: Record<string, string[]> };

export interface RawResult<T> {
  data?: T;
  error?: unknown;
  response?: Response;
}

function outcome<T>(result: RawResult<T>, fallback?: T): Outcome<T> {
  const status = result.response?.status ?? 0;
  if (result.response?.ok) return { ok: true, data: (result.data ?? fallback) as T };
  const errors = (result.error as { errors?: Record<string, string[]> } | undefined)?.errors;
  return { ok: false, status, errors: errors ?? {} };
}

export async function guarded<T>(
  call: () => Promise<RawResult<T>>,
  fallback?: T,
): Promise<Outcome<T>> {
  try {
    return outcome(await call(), fallback);
  } catch {
    return { ok: false, status: 0, errors: {} };
  }
}

export function toSummary(patient: PatientResponse): PatientSummary {
  return {
    id: patient.id,
    fullName: patient.fullName,
    socialName: patient.socialName,
    birthDate: patient.birthDate,
  };
}

/** Page size for patient lists; small so the first paint is fast. */
export const PATIENT_PAGE_SIZE = 10;

/** Prefetch trigger: the Nth item (1-based) of the last loaded page. */
export const PREFETCH_AT = 5;

/** Index of the item that triggers the next page fetch (5th item of the last page). */
export function prefetchIndex(total: number, lastPageStart: number): number {
  if (total <= 0) return -1;
  return Math.min(lastPageStart + PREFETCH_AT - 1, total - 1);
}

/** Wraps the generated client; pages never call it directly. */
@Injectable({ providedIn: 'root' })
export class PatientsService {
  /** Bumped after any change so open lists reload. */
  readonly version = signal(0);

  /** Empty term lists the most recent patients; follow `nextCursor` for the next page. */
  search(q: string, cursor?: string | null): Promise<Outcome<PatientPage>> {
    return guarded(() =>
      getApiPatients({
        query: { q: q || undefined, cursor: cursor ?? undefined, pageSize: PATIENT_PAGE_SIZE },
      }),
    );
  }

  get(id: string): Promise<Outcome<PatientResponse>> {
    return guarded(() => getApiPatientsById({ path: { id } }));
  }

  async create(body: PatientRequest): Promise<Outcome<PatientResponse>> {
    const result = await guarded(() => postApiPatients({ body }));
    if (result.ok) this.version.update((v) => v + 1);
    return result;
  }

  async update(id: string, body: PatientUpdateRequest): Promise<Outcome<PatientResponse>> {
    const result = await guarded(() => putApiPatientsById({ path: { id }, body }));
    if (result.ok) this.version.update((v) => v + 1);
    return result;
  }

  async changeDocument(id: string, cpf: string): Promise<Outcome<void>> {
    const result = await guarded(
      () => putApiPatientsByIdDocument({ path: { id }, body: { cpf } }),
      undefined,
    );
    if (result.ok) this.version.update((v) => v + 1);
    return result;
  }

  async addGuardian(id: string, guardianPatientId: string): Promise<Outcome<GuardianshipResponse>> {
    const result = await guarded(() =>
      postApiPatientsByIdGuardians({ path: { id }, body: { guardianPatientId } }),
    );
    if (result.ok) this.version.update((v) => v + 1);
    return result;
  }

  async removeGuardian(id: string, guardianId: string): Promise<Outcome<void>> {
    const result = await guarded(
      () => deleteApiPatientsByIdGuardiansByGuardianId({ path: { id, guardianId } }),
      undefined,
    );
    if (result.ok) this.version.update((v) => v + 1);
    return result;
  }

  /** Link between the patient record and an app account: none, pending (awaiting the account) or active. */
  accountLink(id: string): Promise<Outcome<AccountLinkResponse>> {
    return guarded(() => getApiPatientsByIdAccountLink({ path: { id } }));
  }

  /** Sends (or resends, replacing the token) the confirmation to the account with this e-mail. */
  inviteAccount(id: string, email: string): Promise<Outcome<AccountLinkResponse>> {
    return guarded(() => postApiPatientsByIdAccountLink({ path: { id }, body: { email } }));
  }

  unlinkAccount(id: string): Promise<Outcome<void>> {
    return guarded(() => deleteApiPatientsByIdAccountLink({ path: { id } }), undefined);
  }

  /** The signed-in account accepts the link sent by e-mail. */
  confirmAccountLink(token: string): Promise<Outcome<AccountLinkConfirmResponse>> {
    return guarded(() => postApiMeAccountLinkConfirm({ body: { token } }));
  }

  /** The account holder removes their own link. */
  unlinkMyAccount(): Promise<Outcome<void>> {
    return guarded(() => deleteApiMeAccountLink(), undefined);
  }

  async verifyGuardian(id: string, guardianId: string): Promise<Outcome<void>> {
    const result = await guarded(
      () => postApiPatientsByIdGuardiansByGuardianIdVerify({ path: { id, guardianId } }),
      undefined,
    );
    if (result.ok) this.version.update((v) => v + 1);
    return result;
  }
}
