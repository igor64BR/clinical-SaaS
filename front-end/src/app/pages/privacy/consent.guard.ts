import { inject } from '@angular/core';
import { type CanActivateChildFn, Router } from '@angular/router';
import { SessionStore } from '../../core/session/session.store';
import { PrivacyService } from './privacy.service';

/**
 * Patient accounts must have accepted the current terms and policy (RNF-LGPD-02) before any
 * `/app` route opens. Team and platform accounts pass. 403/404 (account without a linked patient)
 * pass too: the server still decides. Any other failure goes to the acceptance screen, which retries.
 * Registered as `canActivateChild` of `/app` so it runs after the parent guards loaded the account context.
 */
export const consentGuard: CanActivateChildFn = async () => {
  const session = inject(SessionStore);
  const privacy = inject(PrivacyService);
  const router = inject(Router);
  if (session.accountKind() !== 'patient' || privacy.consentSettled()) return true;

  const result = await privacy.status();
  if (result.ok) {
    if (!result.data.consentRequired) {
      privacy.consentSettled.set(true);
      return true;
    }
    return router.createUrlTree(['/app/aceite']);
  }
  if (result.status === 403 || result.status === 404) return true;
  return router.createUrlTree(['/app/aceite']);
};
