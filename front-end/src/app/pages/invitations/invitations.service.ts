import { Injectable } from '@angular/core';
import {
  getApiInvitations,
  getApiUnits,
  postApiInvitations,
  postApiInvitationsByIdResend,
  postApiInvitationsByIdRevoke,
} from '../../api/generated/sdk.gen';
import type { InvitationResponse, UnitResponse } from '../../api/generated/types.gen';
import { guarded, type Outcome } from '../patients/patients.service';
import type { InvitationRole } from './invitation-rules';

/** Team invitations of the organization (invitations.manage). */
@Injectable({ providedIn: 'root' })
export class InvitationsService {
  /** Last list seen: the detail opens from here without another call. */
  private readonly seen = new Map<string, InvitationResponse>();

  async list(): Promise<Outcome<InvitationResponse[]>> {
    const result = await guarded(() => getApiInvitations(), []);
    if (result.ok) {
      this.seen.clear();
      for (const item of result.data) this.seen.set(item.id, item);
    }
    return result;
  }

  async find(id: string): Promise<InvitationResponse | null> {
    if (!this.seen.has(id)) await this.list();
    return this.seen.get(id) ?? null;
  }

  async create(
    email: string,
    role: InvitationRole,
    unitId: string,
  ): Promise<Outcome<InvitationResponse>> {
    return this.remember(guarded(() => postApiInvitations({ body: { email, role, unitId } })));
  }

  async resend(id: string): Promise<Outcome<InvitationResponse>> {
    return this.remember(guarded(() => postApiInvitationsByIdResend({ path: { id } })));
  }

  async revoke(id: string): Promise<Outcome<void>> {
    const result = await guarded(() => postApiInvitationsByIdRevoke({ path: { id } }));
    const current = this.seen.get(id);
    if (result.ok && current) this.seen.set(id, { ...current, status: 'revoked' });
    return result;
  }

  async activeUnits(): Promise<Outcome<UnitResponse[]>> {
    const result = await guarded(() => getApiUnits(), []);
    return result.ok ? { ok: true, data: result.data.filter((u) => u.isActive) } : result;
  }

  private async remember(
    pending: Promise<Outcome<InvitationResponse>>,
  ): Promise<Outcome<InvitationResponse>> {
    const result = await pending;
    if (result.ok) this.seen.set(result.data.id, result.data);
    return result;
  }
}
