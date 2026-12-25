import { Injectable, signal } from '@angular/core';
import {
  getApiMePrivacy,
  getApiMePrivacyAccessLog,
  getApiMePrivacyExportsById,
  getApiMePrivacyRequests,
  getApiPrivacyRequests,
  postApiMePrivacyConsents,
  postApiMePrivacyRequests,
  postApiPatientsByIdAccountLink,
  postApiPatientsByIdPrivacyRequests,
  postApiPrivacyRequestsByIdReject,
  postApiPrivacyRequestsByIdResolve,
} from '../../api/generated/sdk.gen';
import type {
  AccessLogPage,
  AccountLinkResponse,
  ConsentResponse,
  PrivacyRequestPage,
  PrivacyRequestResponse,
  PrivacyStatusResponse,
} from '../../api/generated/types.gen';
import { guarded, type Outcome, type RawResult } from '../patients/patients.service';
import type { RequestStatus, RequestType } from './privacy-rules';

export const ACCESS_LOG_PAGE_SIZE = 10;
export const QUEUE_PAGE_SIZE = 20;
const LOOKUP_PAGE_SIZE = 100;
const STATUSES: readonly RequestStatus[] = ['open', 'done', 'rejected'];

/** Everything the LGPD screens ask from the API (/api/me/privacy/*, /api/privacy-requests, patient account). */
@Injectable({ providedIn: 'root' })
export class PrivacyService {
  /** Set once the current terms are known accepted: the route guard stops asking. */
  readonly consentSettled = signal(false);
  /** Requests seen in the last queue pages: the detail opens from here without a second call. */
  private readonly seen = new Map<string, PrivacyRequestResponse>();

  async status(): Promise<Outcome<PrivacyStatusResponse>> {
    return guarded(() => getApiMePrivacy());
  }

  async accept(document: 'terms' | 'privacy', version: string): Promise<Outcome<ConsentResponse>> {
    return guarded(() => postApiMePrivacyConsents({ body: { document, version } }));
  }

  async myRequests(): Promise<Outcome<PrivacyRequestResponse[]>> {
    return guarded(() => getApiMePrivacyRequests());
  }

  async openOwn(type: RequestType, details: string): Promise<Outcome<PrivacyRequestResponse>> {
    return guarded(() => postApiMePrivacyRequests({ body: { type, details: details || null } }));
  }

  /** Export file as a blob; 410 means it expired. */
  async downloadExport(id: string): Promise<Outcome<Blob>> {
    return guarded<Blob>(
      async () =>
        (await getApiMePrivacyExportsById({ path: { id }, parseAs: 'blob' })) as RawResult<Blob>,
    );
  }

  async accessLog(page: number): Promise<Outcome<AccessLogPage>> {
    return guarded(() =>
      getApiMePrivacyAccessLog({ query: { page, pageSize: ACCESS_LOG_PAGE_SIZE } }),
    );
  }

  async queue(
    status: RequestStatus,
    page: number,
    pageSize = QUEUE_PAGE_SIZE,
  ): Promise<Outcome<PrivacyRequestPage>> {
    const result = await guarded(() =>
      getApiPrivacyRequests({ query: { status, page, pageSize } }),
    );
    if (result.ok) result.data.items.forEach((r) => this.seen.set(r.id, r));
    return result;
  }

  /** The API has no get-by-id: look the request up in the status lists (direct link or reload). */
  async find(id: string, fresh = false): Promise<PrivacyRequestResponse | null> {
    const cached = this.seen.get(id);
    if (cached && !fresh) return cached;
    for (const status of STATUSES) {
      const result = await this.queue(status, 1, LOOKUP_PAGE_SIZE);
      if (!result.ok) continue;
      const hit = result.data.items.find((r) => r.id === id);
      if (hit) return hit;
    }
    return null;
  }

  async resolve(
    id: string,
    response: string,
    confirm = false,
  ): Promise<Outcome<PrivacyRequestResponse>> {
    const result = await guarded(() =>
      postApiPrivacyRequestsByIdResolve({
        path: { id },
        body: { response: response || null, confirm: confirm || null },
      }),
    );
    if (result.ok) this.seen.set(id, result.data);
    return result;
  }

  async reject(id: string, response: string): Promise<Outcome<PrivacyRequestResponse>> {
    const result = await guarded(() =>
      postApiPrivacyRequestsByIdReject({ path: { id }, body: { response } }),
    );
    if (result.ok) this.seen.set(id, result.data);
    return result;
  }

  async linkAccount(patientId: string, email: string): Promise<Outcome<AccountLinkResponse>> {
    return guarded(() =>
      postApiPatientsByIdAccountLink({ path: { id: patientId }, body: { email } }),
    );
  }

  async openForPatient(
    patientId: string,
    type: RequestType,
    details: string,
  ): Promise<Outcome<PrivacyRequestResponse>> {
    return guarded(() =>
      postApiPatientsByIdPrivacyRequests({
        path: { id: patientId },
        body: { type, details: details || null },
      }),
    );
  }
}

/** Hands a blob to the browser as a file download. */
export function saveBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}
