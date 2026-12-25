import type { Routes } from '@angular/router';
import { permissionGuard, platformGuard } from '../../core/session/guards';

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
        canActivate: [platformGuard],
        loadComponent: () => import('./organization-form.page').then((m) => m.OrganizationFormPage),
      },
      {
        path: ':id/suporte',
        canActivate: [platformGuard],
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
