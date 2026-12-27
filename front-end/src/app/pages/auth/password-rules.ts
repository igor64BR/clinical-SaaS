import type { AbstractControl, ValidationErrors } from '@angular/forms';
import type { ActivatedRoute } from '@angular/router';

/** Mirrors the back-end Identity policy (RequiredLength = 10, no character classes). */
export const MIN_PASSWORD_LENGTH = 10;

/** Group validator: `password` and `confirm` must match. */
export function matchingPasswords(group: AbstractControl): ValidationErrors | null {
  const password = group.get('password')?.value;
  const confirm = group.get('confirm')?.value;
  return confirm && password !== confirm ? { mismatch: true } : null;
}

/**
 * Reads the single-use token from the e-mail link and drops it from the address bar, so it does not
 * stay in the history or leak through the Referer header.
 */
export function takeToken(route: ActivatedRoute): string {
  const token = route.snapshot.queryParamMap.get('token') ?? '';
  if (token && typeof history !== 'undefined') {
    history.replaceState(history.state, '', location.pathname);
  }
  return token;
}
