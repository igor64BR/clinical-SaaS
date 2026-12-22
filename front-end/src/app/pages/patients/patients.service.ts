import { Injectable, signal } from '@angular/core';
import {
  deleteApiPatientsByIdGuardiansByGuardianId,
  getApiPatients,
  getApiPatientsById,
  postApiPatients,
  postApiPatientsByIdGuardians,
  postApiPatientsByIdGuardiansByGuardianIdVerify,
  putApiPatientsById,
  putApiPatientsByIdDocument,
} from '../../api/generated/sdk.gen';
import type {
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

interface RawResult<T> {
  data?: T;
  error?: unknown;
  response?: Response;
}

const RECENT_LIMIT = 8;

function outcome<T>(result: RawResult<T>, fallback?: T): Outcome<T> {
  const status = result.response?.status ?? 0;
  if (result.response?.ok) return { ok: true, data: (result.data ?? fallback) as T };
  const errors = (result.error as { errors?: Record<string, string[]> } | undefined)?.errors;
  return { ok: false, status, errors: errors ?? {} };
}

async function guarded<T>(call: () => Promise<RawResult<T>>, fallback?: T): Promise<Outcome<T>> {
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

/** Wraps the generated client; pages never call it directly. */
@Injectable({ providedIn: 'root' })
export class PatientsService {
  /** Bumped after any change so open lists reload. */
  readonly version = signal(0);

  /**
   * Patients registered or opened in this app session, newest first. The API requires a search term,
   * so this is what the list shows before the first search (kept in memory only: no clinical data in storage).
   */
  readonly recent = signal<PatientSummary[]>([]);

  search(q: string, page = 1): Promise<Outcome<PatientPage>> {
    return guarded(() => getApiPatients({ query: { q, page } }));
  }

  get(id: string): Promise<Outcome<PatientResponse>> {
    return guarded(() => getApiPatientsById({ path: { id } }));
  }

  async create(body: PatientRequest): Promise<Outcome<PatientResponse>> {
    const result = await guarded(() => postApiPatients({ body }));
    if (result.ok) this.changed(result.data);
    return result;
  }

  async update(id: string, body: PatientUpdateRequest): Promise<Outcome<PatientResponse>> {
    const result = await guarded(() => putApiPatientsById({ path: { id }, body }));
    if (result.ok) this.changed(result.data);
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

  async verifyGuardian(id: string, guardianId: string): Promise<Outcome<void>> {
    const result = await guarded(
      () => postApiPatientsByIdGuardiansByGuardianIdVerify({ path: { id, guardianId } }),
      undefined,
    );
    if (result.ok) this.version.update((v) => v + 1);
    return result;
  }

  /** Remembers a patient for the empty-search list. */
  remember(patient: PatientResponse): void {
    const summary = toSummary(patient);
    this.recent.update((list) =>
      [summary, ...list.filter((p) => p.id !== summary.id)].slice(0, RECENT_LIMIT),
    );
  }

  private changed(patient: PatientResponse): void {
    this.remember(patient);
    this.version.update((v) => v + 1);
  }
}
