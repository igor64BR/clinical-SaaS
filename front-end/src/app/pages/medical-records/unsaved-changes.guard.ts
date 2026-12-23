import { inject } from '@angular/core';
import type { CanDeactivateFn } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';

export interface HasUnsavedChanges {
  hasUnsavedChanges(): boolean;
}

/** Asks before leaving a screen with text that was not saved (no server draft exists). */
export const unsavedChangesGuard: CanDeactivateFn<HasUnsavedChanges> = (component) => {
  if (!component.hasUnsavedChanges()) return true;
  const transloco = inject(TranslocoService);
  return inject(ConfirmDialogService).confirm({
    title: transloco.translate('medicalRecords.form.leaveTitle'),
    consequence: transloco.translate('medicalRecords.form.leaveMessage'),
    confirmLabel: transloco.translate('medicalRecords.form.leaveConfirm'),
    cancelLabel: transloco.translate('medicalRecords.form.leaveStay'),
  });
};
