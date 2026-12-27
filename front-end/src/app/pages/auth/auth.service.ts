import { Injectable } from '@angular/core';
import {
  getApiInvitationsAcceptByToken,
  postApiAuthPasswordForgot,
  postApiAuthPasswordReset,
  postApiInvitationsAccept,
} from '../../api/generated/sdk.gen';
import type {
  AcceptInvitationResponse,
  InvitationPreviewResponse,
} from '../../api/generated/types.gen';
import { guarded, type Outcome } from '../patients/patients.service';

/** `extensions.code` the back sends when the invited e-mail belongs to a patient account. */
export const PATIENT_ACCOUNT_CODE = 'invitation-patient-account';

/** Reads the fixed `code` of the ProblemDetails; the title is free text and may change. */
export function isPatientAccountConflict(status: number, problem: unknown): boolean {
  return status === 409 && (problem as { code?: unknown } | null)?.code === PATIENT_ACCOUNT_CODE;
}

export type AcceptOutcome =
  | { ok: true; data: AcceptInvitationResponse }
  | { ok: false; status: number; errors: Record<string, string[]>; patientAccount?: boolean };

/** Anonymous account flows: password recovery and team invitation acceptance. */
@Injectable({ providedIn: 'root' })
export class AuthFlowsService {
  /** Always 202 for any e-mail (no account enumeration); 429 when asked too often. */
  async forgot(email: string): Promise<Outcome<unknown>> {
    return guarded(() => postApiAuthPasswordForgot({ body: { email } }), null);
  }

  /** 204 on success; 400 without `newPassword` errors means the link is invalid or expired. */
  async reset(token: string, newPassword: string): Promise<Outcome<void>> {
    return guarded(() => postApiAuthPasswordReset({ body: { token, newPassword } }));
  }

  async preview(token: string): Promise<Outcome<InvitationPreviewResponse>> {
    return guarded(() => getApiInvitationsAcceptByToken({ path: { token } }));
  }

  /** `name` and `password` only when the invited e-mail has no account yet. */
  async accept(
    token: string,
    name: string | null,
    password: string | null,
  ): Promise<AcceptOutcome> {
    let problem: unknown = null;
    const result = await guarded(async () => {
      const raw = await postApiInvitationsAccept({ body: { token, name, password } });
      problem = raw.error ?? null;
      return raw;
    });
    if (result.ok) return result;
    return {
      ...result,
      patientAccount: isPatientAccountConflict(result.status, problem),
    };
  }
}
