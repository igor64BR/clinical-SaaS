import { Injectable } from '@angular/core';
import {
  getApiDentistryLegend,
  getApiDentistryPatientsByPatientIdOdontogram,
  getApiDentistryPatientsByPatientIdOdontogramTeethByToothHistory,
  getApiDentistryProcedures,
  postApiDentistryPatientsByPatientIdOdontogramEntries,
} from '../../api/generated/sdk.gen';
import type {
  EntryBatchRequest,
  LegendResponse,
  OdontogramResponse,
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
}
