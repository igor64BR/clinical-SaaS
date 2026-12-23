import { Injectable } from '@angular/core';
import {
  getApiDentistryLegend,
  getApiDentistryPatientsByPatientIdTreatmentPlans,
  getApiDentistryPatientsByPatientIdTreatmentPlansByPlanId,
  postApiDentistryPatientsByPatientIdTreatmentPlans,
  postApiDentistryPatientsByPatientIdTreatmentPlansByPlanIdActivate,
  putApiDentistryPatientsByPatientIdTreatmentPlansByPlanIdItems,
  getApiDentistryPatientsByPatientIdOdontogram,
  getApiDentistryPatientsByPatientIdOdontogramTeethByToothHistory,
  getApiDentistryProcedures,
  postApiDentistryPatientsByPatientIdOdontogramEntries,
  postApiDentistryPatientsByPatientIdOdontogramEntriesByEntryIdVoid,
  getApiDentistryPatientsByPatientIdOdontogramDraft,
  putApiDentistryPatientsByPatientIdOdontogramDraft,
  deleteApiDentistryPatientsByPatientIdOdontogramDraft,
} from '../../api/generated/sdk.gen';
import type {
  DraftResponse,
  EntryBatchRequest,
  EntryResponse,
  EntryItemRequest,
  LegendResponse,
  OdontogramResponse,
  PlanItemRequest,
  PlanResponse,
  PlanSummaryResponse,
  ProcedureResponse,
  ToothHistoryResponse,
} from '../../api/generated/types.gen';
import { guarded, type Outcome } from '../patients/patients.service';

/** Wraps the generated client for dentistry. Holds no clinical state. */
@Injectable({ providedIn: 'root' })
export class DentistryService {
  legend(): Promise<Outcome<LegendResponse>> {
    return guarded(() => getApiDentistryLegend());
  }

  procedures(): Promise<Outcome<ProcedureResponse[]>> {
    return guarded(() => getApiDentistryProcedures());
  }

  /** Current state, or the state at `at` (ISO instant) when given. */
  odontogram(
    patientId: string,
    dentition: string,
    at?: string,
  ): Promise<Outcome<OdontogramResponse>> {
    return guarded(() =>
      getApiDentistryPatientsByPatientIdOdontogram({
        path: { patientId },
        query: { dentition, ...(at ? { at } : {}) },
      }),
    );
  }

  history(patientId: string, tooth: number): Promise<Outcome<ToothHistoryResponse>> {
    return guarded(() =>
      getApiDentistryPatientsByPatientIdOdontogramTeethByToothHistory({
        path: { patientId, tooth },
      }),
    );
  }

  saveEntries(patientId: string, body: EntryBatchRequest): Promise<Outcome<unknown>> {
    return guarded(() =>
      postApiDentistryPatientsByPatientIdOdontogramEntries({ path: { patientId }, body }),
    );
  }

  /** Voids an entry of the author. 400 bad reason, 403 not the author, 404/409 gone or voided. */
  voidEntry(patientId: string, entryId: string, reason: string): Promise<Outcome<EntryResponse>> {
    return guarded(() =>
      postApiDentistryPatientsByPatientIdOdontogramEntriesByEntryIdVoid({
        path: { patientId, entryId },
        body: { reason: reason.trim() },
      }),
    );
  }

  /** Server draft of the author's pending marks; 404 when there is none. */
  draft(patientId: string): Promise<Outcome<DraftResponse>> {
    return guarded(() =>
      getApiDentistryPatientsByPatientIdOdontogramDraft({ path: { patientId } }),
    );
  }

  /** Replaces the draft. `version` goes in If-Match (omitted on create); empty items delete it (204). */
  saveDraft(
    patientId: string,
    items: EntryItemRequest[],
    version: string | null,
  ): Promise<Outcome<DraftResponse | void>> {
    return guarded(() =>
      putApiDentistryPatientsByPatientIdOdontogramDraft({
        path: { patientId },
        body: { items },
        ...(version ? { headers: { 'If-Match': version } } : {}),
      }),
    );
  }

  deleteDraft(patientId: string): Promise<Outcome<unknown>> {
    return guarded(() =>
      deleteApiDentistryPatientsByPatientIdOdontogramDraft({ path: { patientId } }),
    );
  }

  plans(patientId: string): Promise<Outcome<PlanSummaryResponse[]>> {
    return guarded(() => getApiDentistryPatientsByPatientIdTreatmentPlans({ path: { patientId } }));
  }

  plan(patientId: string, planId: string): Promise<Outcome<PlanResponse>> {
    return guarded(() =>
      getApiDentistryPatientsByPatientIdTreatmentPlansByPlanId({ path: { patientId, planId } }),
    );
  }

  createPlan(patientId: string, basedOn: string | null): Promise<Outcome<PlanResponse>> {
    return guarded(() =>
      postApiDentistryPatientsByPatientIdTreatmentPlans({ path: { patientId }, body: { basedOn } }),
    );
  }

  /** Replaces the items of a draft. `revision` goes in If-Match: a stale one answers 409. */
  replaceItems(
    patientId: string,
    planId: string,
    revision: number,
    items: PlanItemRequest[],
  ): Promise<Outcome<PlanResponse>> {
    return guarded(() =>
      putApiDentistryPatientsByPatientIdTreatmentPlansByPlanIdItems({
        path: { patientId, planId },
        body: { items },
        headers: { 'If-Match': String(revision) },
      }),
    );
  }

  activate(patientId: string, planId: string): Promise<Outcome<PlanResponse>> {
    return guarded(() =>
      postApiDentistryPatientsByPatientIdTreatmentPlansByPlanIdActivate({
        path: { patientId, planId },
      }),
    );
  }
}
