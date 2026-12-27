import type { AbstractControl, ValidationErrors } from '@angular/forms';

/** Mirrors the back-end Identity policy (RequiredLength = 10, no character classes). */
export const MIN_PASSWORD_LENGTH = 10;

/** Group validator: `password` and `confirm` must match. */
export function matchingPasswords(group: AbstractControl): ValidationErrors | null {
  const password = group.get('password')?.value;
  const confirm = group.get('confirm')?.value;
  return confirm && password !== confirm ? { mismatch: true } : null;
}
