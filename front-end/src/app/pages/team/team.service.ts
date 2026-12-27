import { Injectable } from '@angular/core';
import {
  getApiProfessionalRegistries,
  getApiProfessionalRegistriesByUserId,
  postApiProfessionalRegistriesByUserIdInactivate,
  postApiProfessionalRegistriesByUserIdValidate,
  putApiProfessionalRegistriesByUserId,
} from '../../api/generated/sdk.gen';
import type { ProfessionalRegistryMemberResponse } from '../../api/generated/types.gen';
import { guarded, type Outcome } from '../patients/patients.service';

/** Everything the Equipe screens ask from the API (/api/professional-registries). Never clinical data. */
@Injectable({ providedIn: 'root' })
export class TeamService {
  list(): Promise<Outcome<ProfessionalRegistryMemberResponse[]>> {
    return guarded(() => getApiProfessionalRegistries());
  }

  get(userId: string): Promise<Outcome<ProfessionalRegistryMemberResponse>> {
    return guarded(() => getApiProfessionalRegistriesByUserId({ path: { userId } }));
  }

  save(
    userId: string,
    number: string,
    uf: string,
  ): Promise<Outcome<ProfessionalRegistryMemberResponse>> {
    return guarded(() =>
      putApiProfessionalRegistriesByUserId({
        path: { userId },
        body: { number: number.trim(), uf },
      }),
    );
  }

  validate(userId: string): Promise<Outcome<ProfessionalRegistryMemberResponse>> {
    return guarded(() => postApiProfessionalRegistriesByUserIdValidate({ path: { userId } }));
  }

  inactivate(userId: string): Promise<Outcome<ProfessionalRegistryMemberResponse>> {
    return guarded(() => postApiProfessionalRegistriesByUserIdInactivate({ path: { userId } }));
  }
}
