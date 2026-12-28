import { Injectable } from '@angular/core';
import {
  getApiIndicators,
  getApiIndicatorsPreferences,
  putApiIndicatorsPreferences,
} from '../../api/generated/sdk.gen';
import type {
  IndicatorPreferencesResponse,
  IndicatorsResponse,
} from '../../api/generated/types.gen';
import { Outcome, guarded } from '../patients/patients.service';
import type { IndicatorFilters, IndicatorQuery } from './indicators-rules';

/** Wraps the generated indicators client; screens never call it directly. */
@Injectable({ providedIn: 'root' })
export class IndicatorsService {
  indicators(query: IndicatorQuery): Promise<Outcome<IndicatorsResponse>> {
    return guarded(() => getApiIndicators({ query }));
  }

  preferences(): Promise<Outcome<IndicatorPreferencesResponse>> {
    return guarded(() => getApiIndicatorsPreferences());
  }

  savePreferences(f: IndicatorFilters): Promise<Outcome<IndicatorPreferencesResponse>> {
    const custom = f.period === 'custom';
    return guarded(() =>
      putApiIndicatorsPreferences({
        body: {
          period: f.period,
          clinicianUserId: f.clinicianUserId || null,
          serviceId: f.serviceId || null,
          from: custom ? f.from : null,
          to: custom ? f.to : null,
        },
      }),
    );
  }
}
