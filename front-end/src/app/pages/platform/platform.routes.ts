import type { Routes } from '@angular/router';
import { permissionGuard, permissionsGuard } from '../../core/session/guards';

const manageGuard = permissionsGuard('platform.organizations.manage');
const supportGuard = permissionsGuard('platform.support-access');

/** Super admin screens (D-96). Every destination is also guarded by the server (RNF-SEG-04). */
export const platformRoutes: Routes = [
  {
    path: 'organizacoes',
    canActivate: [permissionGuard],
    data: { destination: 'organizacoes' },
    children: [
      {
        path: '',
        loadComponent: () => import('./organizations.page').then((m) => m.OrganizationsPage),
      },
      {
        path: 'nova',
        canActivate: [manageGuard],
        loadComponent: () => import('./organization-form.page').then((m) => m.OrganizationFormPage),
      },
      {
        path: ':id/suporte',
        canActivate: [supportGuard],
        loadComponent: () => import('./support.page').then((m) => m.SupportPage),
      },
      {
        path: ':id',
        loadComponent: () =>
          import('./organization-detail.page').then((m) => m.OrganizationDetailPage),
      },
    ],
  },
  {
    path: 'plataforma',
    canActivate: [permissionGuard],
    data: { destination: 'plataforma' },
    loadComponent: () => import('./overview.page').then((m) => m.OverviewPage),
  },
  {
    path: 'auditoria-plataforma',
    canActivate: [permissionGuard],
    data: { destination: 'auditoria-plataforma' },
    loadComponent: () => import('./platform-audit.page').then((m) => m.PlatformAuditPage),
  },
];
