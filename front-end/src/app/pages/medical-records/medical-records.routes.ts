import type { Routes } from '@angular/router';
import { permissionMatch } from '../../core/session/guards';
import { READ_PERMISSION } from './medical-records-rules';
import { unsavedChangesGuard } from './unsaved-changes.guard';

const noAccess = () =>
  import('./medical-records-no-access.component').then((m) => m.MedicalRecordsNoAccess);

const canRead = permissionMatch(READ_PERMISSION);

/**
 * Children of `/app/pacientes`. Without `medical-records.read` the same URL shows the "no access"
 * screen in place (no redirect, no data request; the server audits its own 403s).
 */
export const medicalRecordsRoutes: Routes = [
  {
    path: ':id/prontuario',
    canMatch: [canRead],
    loadComponent: () => import('./record.page').then((m) => m.MedicalRecordPage),
  },
  {
    path: ':id/prontuario/anamnese',
    canMatch: [canRead],
    loadComponent: () => import('./anamnesis.page').then((m) => m.AnamnesisPage),
  },
  {
    path: ':id/prontuario/evolucoes/nova',
    canMatch: [canRead],
    canDeactivate: [unsavedChangesGuard],
    loadComponent: () => import('./evolution-form.page').then((m) => m.EvolutionFormPage),
  },
  {
    path: ':id/prontuario/evolucoes/:evolutionId',
    canMatch: [canRead],
    loadComponent: () => import('./evolution-detail.page').then((m) => m.EvolutionDetailPage),
  },
  { path: ':id/prontuario', loadComponent: noAccess },
  { path: ':id/prontuario/anamnese', loadComponent: noAccess },
  { path: ':id/prontuario/evolucoes/:evolutionId', loadComponent: noAccess },
];
