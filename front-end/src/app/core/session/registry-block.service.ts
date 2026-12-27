import { Injectable, signal } from '@angular/core';

/** Error code of the 403 the API answers on a clinical write when the professional registry is not active (RN-22). */
export const REGISTRY_INACTIVE_CODE = 'professional_registry_inactive';

/** Set by the API client when a clinical write is refused for the registry; the shell shows the explanation. */
@Injectable({ providedIn: 'root' })
export class RegistryBlockService {
  private readonly state = signal(false);
  readonly blocked = this.state.asReadonly();

  report(): void {
    this.state.set(true);
  }

  dismiss(): void {
    this.state.set(false);
  }
}

/** True when the response is the registry 403. Reads a clone: the caller still gets an unread body. */
export async function isRegistryBlock(response: Response): Promise<boolean> {
  if (response.status !== 403) return false;
  try {
    const body = (await response.clone().json()) as { code?: unknown };
    return body.code === REGISTRY_INACTIVE_CODE;
  } catch {
    return false;
  }
}
