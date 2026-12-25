import { inject } from '@angular/core';
import { type CanActivateFn, type CanMatchFn, Router } from '@angular/router';
import { findDestination, homePathFor, isVisible } from '../navigation/nav-destinations';
import { SessionStore } from './session.store';

/** Signed in. Otherwise goes to the login screen keeping the target as returnUrl. */
export const authGuard: CanActivateFn = (_route, state) => {
  const session = inject(SessionStore);
  if (session.isAuthenticated()) return true;
  return inject(Router).createUrlTree(['/entrar'], { queryParams: { returnUrl: state.url } });
};

/** Team users with more than one organization must pick one first; context must be loaded. */
export const orgGuard: CanActivateFn = async () => {
  const session = inject(SessionStore);
  const router = inject(Router);
  if (!session.hasOrganization() && session.organizations().length > 1) {
    return router.createUrlTree(['/organizacao']);
  }

  if (!session.context() && !(await session.loadContext())) {
    await session.clear();
    return router.createUrlTree(['/entrar']);
  }

  return true;
};

/** Reads `data.destination`; hidden destination = forbidden page. The server still decides (RNF-SEG-04). */
export const permissionGuard: CanActivateFn = (route) => {
  const session = inject(SessionStore);
  const destination = findDestination(route.data['destination'] as string);
  if (destination && isVisible(destination, session.context())) return true;
  return inject(Router).createUrlTree(['/app/sem-permissao']);
};

/** Route needs one specific permission (hidden UI is not security; the server still decides). */
export const permissionsGuard =
  (permission: string): CanActivateFn =>
  () =>
    inject(SessionStore).hasPermission(permission)
      ? true
      : inject(Router).createUrlTree(['/app/sem-permissao']);

/** `/app` with no child: first built destination of the profile, or the neutral home. Never a 403. */
export const homeRedirectGuard: CanActivateFn = () =>
  inject(Router).createUrlTree(['/app', homePathFor(inject(SessionStore).context())]);

/** Login and organization screens are for signed-out users only. */
export const guestGuard: CanActivateFn = () => {
  const session = inject(SessionStore);
  return session.isAuthenticated() && session.context()
    ? inject(Router).createUrlTree(['/app'])
    : true;
};

/**
 * Route variant that only matches with the permission. Put a fallback route (same path) after it
 * to show an in-place "no access" screen instead of redirecting. The server still decides.
 */
export const permissionMatch =
  (permission: string): CanMatchFn =>
  () =>
    inject(SessionStore).hasPermission(permission);

/**
 * Platform-only route. `/me/context` carries no platform permissions, only the account kind, so the
 * kind is what the UI can check. The server still authorizes every `/api/platform/*` call.
 */
export const platformGuard: CanActivateFn = () =>
  inject(SessionStore).accountKind() === 'platform'
    ? true
    : inject(Router).createUrlTree(['/app/sem-permissao']);
