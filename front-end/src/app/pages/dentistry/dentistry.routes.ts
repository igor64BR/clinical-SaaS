import type { Routes } from '@angular/router';
import { permissionGuard, permissionMatch } from '../../core/session/guards';
import { READ_PERMISSION } from './dentistry-rules';
import { pendingMarksGuard } from './pending-changes.guard';

const noAccess = () =>
  import('../medical-records/medical-records-no-access.component').then(
    (m) => m.MedicalRecordsNoAccess,
  );

/**
 * Siblings of the patients layout, so the drawing gets the full width (both arches at >= 992 px).
 * Without `dentistry.read` the URL shows "no access" in place.
 */
export const dentistryRoutes: Routes = [
  {
    path: 'pacientes/:id/odonto',
    canActivate: [permissionGuard],
    data: { destination: 'pacientes' },
    canMatch: [permissionMatch(READ_PERMISSION)],
    canDeactivate: [pendingMarksGuard],
    loadComponent: () => import('./odontogram.page').then((m) => m.OdontogramPage),
  },
  {
    path: 'pacientes/:id/odonto/plano',
    canActivate: [permissionGuard],
    data: { destination: 'pacientes' },
    canMatch: [permissionMatch(READ_PERMISSION)],
    loadComponent: () => import('./plan.page').then((m) => m.PlanPage),
  },
  {
    path: 'pacientes/:id/odonto',
    canActivate: [permissionGuard],
    data: { destination: 'pacientes' },
    loadComponent: noAccess,
  },
  {
    path: 'pacientes/:id/odonto/plano',
    canActivate: [permissionGuard],
    data: { destination: 'pacientes' },
    loadComponent: noAccess,
  },
];
