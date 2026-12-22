import type { Routes } from '@angular/router';
import { NAV_DESTINATIONS } from './core/navigation/nav-destinations';
import { designRoutes } from './design/design.routes';
import {
  authGuard,
  guestGuard,
  homeRedirectGuard,
  orgGuard,
  permissionGuard,
  permissionsGuard,
} from './core/session/guards';

const writeGuard = permissionsGuard('patients.write');

const destinationRoutes: Routes = NAV_DESTINATIONS.filter((dest) => !dest.built).map((dest) => ({
  path: dest.path,
  canActivate: [permissionGuard],
  data: { destination: dest.id },
  loadComponent: () => import('./shell/shell-pages').then((m) => m.PlaceholderPage),
}));

export const routes: Routes = [
  ...designRoutes,
  {
    path: 'entrar',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/login/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'organizacao',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/organization/organization-picker.page').then((m) => m.OrganizationPickerPage),
  },
  {
    path: 'app',
    canActivate: [authGuard, orgGuard],
    loadComponent: () => import('./shell/shell.component').then((m) => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', canActivate: [homeRedirectGuard], children: [] },
      {
        path: 'inicio',
        loadComponent: () => import('./shell/home.page').then((m) => m.HomePage),
      },
      { path: 'mais', loadComponent: () => import('./shell/shell-pages').then((m) => m.MorePage) },
      {
        path: 'sem-permissao',
        loadComponent: () => import('./shell/shell-pages').then((m) => m.ForbiddenPage),
      },
      {
        path: 'unidades',
        canActivate: [permissionGuard],
        data: { destination: 'unidades' },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./pages/units/units-list.page').then((m) => m.UnitsListPage),
          },
          {
            path: 'nova',
            loadComponent: () => import('./pages/units/unit-form.page').then((m) => m.UnitFormPage),
          },
          {
            path: ':id',
            loadComponent: () => import('./pages/units/unit-form.page').then((m) => m.UnitFormPage),
          },
        ],
      },
      {
        path: 'pacientes',
        canActivate: [permissionGuard],
        data: { destination: 'pacientes' },
        loadComponent: () =>
          import('./pages/patients/patients-layout.page').then((m) => m.PatientsLayoutPage),
        children: [
          {
            path: 'novo',
            canActivate: [writeGuard],
            loadComponent: () =>
              import('./pages/patients/patient-form.page').then((m) => m.PatientFormPage),
          },
          {
            path: ':id/editar',
            canActivate: [writeGuard],
            loadComponent: () =>
              import('./pages/patients/patient-form.page').then((m) => m.PatientFormPage),
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./pages/patients/patient-detail.page').then((m) => m.PatientDetailPage),
          },
        ],
      },
      ...destinationRoutes,
    ],
  },
  { path: '', pathMatch: 'full', redirectTo: 'app' },
  { path: '**', redirectTo: 'app' },
];
