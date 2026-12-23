import { inject, Injectable } from '@angular/core';
import {
  getApiMedicalRecordsByPatientId,
  getApiMedicalRecordsByPatientIdEvolutions,
  getApiMedicalRecordsByPatientIdAnamnesisVersions,
  getApiMedicalRecordsByPatientIdEvolutionsByEvolutionId,
  getApiMedicalRecordsTemplatesAnamnesis,
  postApiMedicalRecordsByPatientIdAnamnesis,
  postApiMedicalRecordsByPatientIdEvolutions,
  postApiMedicalRecordsByPatientIdEvolutionsByEvolutionIdAddenda,
} from '../../api/generated/sdk.gen';
import type {
  AddendumRequest,
  AddendumResponse,
  AnamnesisRequest,
  AnamnesisTemplateResponse,
  AnamnesisVersionResponse,
  EvolutionPage,
  EvolutionRequest,
  EvolutionResponse,
  MedicalRecordResponse,
} from '../../api/generated/types.gen';
import { SchedulingService } from '../agenda/scheduling.service';
import { guarded, type Outcome } from '../patients/patients.service';

/** Evolutions per page (the API default); "load more" asks for the next one. */
export const EVOLUTION_PAGE_SIZE = 20;

/** Wraps the generated client for the medical record. Holds no clinical state. */
@Injectable({ providedIn: 'root' })
export class MedicalRecordsService {
  private readonly scheduling = inject(SchedulingService);

  /** Time zone of a unit, to show clinical timestamps where they happened. */
  zoneOf(unitId: string): Promise<string> {
    return this.scheduling.timeZoneOf(unitId);
  }

  record(patientId: string): Promise<Outcome<MedicalRecordResponse>> {
    return guarded(() => getApiMedicalRecordsByPatientId({ path: { patientId } }));
  }

  evolutions(patientId: string, page: number): Promise<Outcome<EvolutionPage>> {
    return guarded(() =>
      getApiMedicalRecordsByPatientIdEvolutions({
        path: { patientId },
        query: { page, pageSize: EVOLUTION_PAGE_SIZE },
      }),
    );
  }

  evolution(patientId: string, evolutionId: string): Promise<Outcome<EvolutionResponse>> {
    return guarded(() =>
      getApiMedicalRecordsByPatientIdEvolutionsByEvolutionId({ path: { patientId, evolutionId } }),
    );
  }

  createEvolution(patientId: string, body: EvolutionRequest): Promise<Outcome<EvolutionResponse>> {
    return guarded(() => postApiMedicalRecordsByPatientIdEvolutions({ path: { patientId }, body }));
  }

  addAddendum(
    patientId: string,
    evolutionId: string,
    body: AddendumRequest,
  ): Promise<Outcome<AddendumResponse>> {
    return guarded(() =>
      postApiMedicalRecordsByPatientIdEvolutionsByEvolutionIdAddenda({
        path: { patientId, evolutionId },
        body,
      }),
    );
  }

  template(): Promise<Outcome<AnamnesisTemplateResponse>> {
    return guarded(() => getApiMedicalRecordsTemplatesAnamnesis());
  }

  anamnesisVersions(patientId: string): Promise<Outcome<AnamnesisVersionResponse[]>> {
    return guarded(() => getApiMedicalRecordsByPatientIdAnamnesisVersions({ path: { patientId } }));
  }

  saveAnamnesis(
    patientId: string,
    body: AnamnesisRequest,
  ): Promise<Outcome<AnamnesisVersionResponse>> {
    return guarded(() => postApiMedicalRecordsByPatientIdAnamnesis({ path: { patientId }, body }));
  }
}
