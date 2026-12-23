import { inject } from '@angular/core';
import type { CanDeactivateFn } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';

export interface HasPendingMarks {
  hasPendingMarks(): boolean;
}

/** Marks live only on the screen until saved, so leaving with pending ones asks first. */
export const pendingMarksGuard: CanDeactivateFn<HasPendingMarks> = (component) => {
  if (!component.hasPendingMarks()) return true;
  const transloco = inject(TranslocoService);
  return inject(ConfirmDialogService).confirm({
    title: transloco.translate('dentistry.leave.title'),
    consequence: transloco.translate('dentistry.leave.message'),
    confirmLabel: transloco.translate('dentistry.leave.confirm'),
    cancelLabel: transloco.translate('dentistry.leave.stay'),
  });
};
