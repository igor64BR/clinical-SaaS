import type { Routes } from '@angular/router';
import { NAV_DESTINATIONS } from './core/navigation/nav-destinations';
import { designRoutes } from './design/design.routes';
import { dentistryRoutes } from './pages/dentistry/dentistry.routes';
import { medicalRecordsRoutes } from './pages/medical-records/medical-records.routes';
import { platformRoutes } from './pages/platform/platform.routes';
import { consentGuard } from './pages/privacy/consent.guard';
import {
  authGuard,
  guestGuard,
  homeRedirectGuard,
  orgGuard,
  permissionGuard,
  permissionsGuard,
} from './core/session/guards';

const writeGuard = permissionsGuard('patients.write');
const schedulingWriteGuard = permissionsGuard('scheduling.write');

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
    // Path fixed by the back end's e-mail link ({AppBaseUrl}/confirm-account-link?token=).
    path: 'confirm-account-link',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/account-link/confirm-account-link.page').then(
        (m) => m.ConfirmAccountLinkPage,
      ),
  },
  {
    path: 'esqueci-senha',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./pages/auth/forgot-password.page').then((m) => m.ForgotPasswordPage),
  },
  {
    // Paths fixed by the back end's e-mail links (AccountMailer, OutboxDispatcher).
    path: 'redefinir-senha',
    loadComponent: () =>
      import('./pages/auth/reset-password.page').then((m) => m.ResetPasswordPage),
  },
  {
    path: 'aceitar-convite',
    loadComponent: () =>
      import('./pages/auth/accept-invitation.page').then((m) => m.AcceptInvitationPage),
  },
  {
    path: 'organizacao',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/organization/organization-picker.page').then((m) => m.OrganizationPickerPage),
  },
  {
    // Outside the shell: no navigation while the terms are pending (RNF-LGPD-02).
    path: 'app/aceite',
    canActivate: [authGuard, orgGuard],
    loadComponent: () => import('./pages/privacy/consent.page').then((m) => m.ConsentPage),
  },
  {
    path: 'app',
    canActivate: [authGuard, orgGuard],
    canActivateChild: [consentGuard],
    loadComponent: () => import('./shell/shell.component').then((m) => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', canActivate: [homeRedirectGuard], children: [] },
      {
        path: 'inicio',
        loadComponent: () => import('./shell/home.page').then((m) => m.HomePage),
      },
      {
        path: 'notificacoes',
        canActivate: [permissionsGuard('notifications.read')],
        loadComponent: () =>
          import('./pages/notifications/notifications.page').then((m) => m.NotificationsPage),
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
            path: 'pagina-publica',
            canActivate: [permissionsGuard('units.manage')],
            loadComponent: () =>
              import('./pages/public-link/public-link.page').then((m) => m.PublicLinkPage),
          },
          {
            path: ':id/politica',
            loadComponent: () =>
              import('./pages/units/unit-policy.page').then((m) => m.UnitPolicyPage),
          },
          {
            path: ':id',
            loadComponent: () => import('./pages/units/unit-form.page').then((m) => m.UnitFormPage),
          },
        ],
      },
      {
        path: 'agendar',
        canActivate: [permissionGuard],
        data: { destination: 'agendar' },
        loadComponent: () =>
          import('./pages/patient-scheduling/book-appointment.page').then(
            (m) => m.BookAppointmentPage,
          ),
      },
      {
        path: 'minhas-consultas',
        canActivate: [permissionGuard],
        data: { destination: 'minhas-consultas' },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./pages/patient-scheduling/my-appointments.page').then(
                (m) => m.MyAppointmentsPage,
              ),
          },
          {
            path: ':id/remarcar',
            loadComponent: () =>
              import('./pages/patient-scheduling/reschedule-appointment.page').then(
                (m) => m.RescheduleAppointmentPage,
              ),
          },
        ],
      },
      {
        path: 'perfil',
        canActivate: [permissionGuard],
        data: { destination: 'perfil' },
        children: [
          {
            path: '',
            loadComponent: () => import('./pages/privacy/profile.page').then((m) => m.ProfilePage),
          },
          {
            path: 'acessos',
            loadComponent: () =>
              import('./pages/privacy/access-log.page').then((m) => m.AccessLogPage),
          },
        ],
      },
      {
        path: 'pedidos-lgpd',
        canActivate: [permissionGuard],
        data: { destination: 'pedidos-lgpd' },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./pages/privacy/queue.page').then((m) => m.PrivacyQueuePage),
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./pages/privacy/request-detail.page').then((m) => m.PrivacyRequestDetailPage),
          },
        ],
      },
      {
        path: 'equipe',
        canActivate: [permissionGuard],
        data: { destination: 'equipe' },
        children: [
          {
            path: '',
            loadComponent: () => import('./pages/team/team-list.page').then((m) => m.TeamListPage),
          },
          {
            path: ':userId',
            loadComponent: () =>
              import('./pages/team/team-member.page').then((m) => m.TeamMemberPage),
          },
        ],
      },
      {
        path: 'convites',
        canActivate: [permissionGuard],
        data: { destination: 'convites' },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./pages/invitations/invitations.page').then((m) => m.InvitationsPage),
          },
          {
            path: 'novo',
            loadComponent: () =>
              import('./pages/invitations/invitation-form.page').then((m) => m.InvitationFormPage),
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./pages/invitations/invitation-detail.page').then(
                (m) => m.InvitationDetailPage,
              ),
          },
        ],
      },
      ...dentistryRoutes,
      ...platformRoutes,
      {
        path: 'pacientes',
        canActivate: [permissionGuard],
        data: { destination: 'pacientes' },
        loadComponent: () =>
          import('./pages/patients/patients-layout.page').then((m) => m.PatientsLayoutPage),
        children: [
          ...medicalRecordsRoutes,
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
      {
        path: 'agenda',
        canActivate: [permissionGuard],
        data: { destination: 'agenda' },
        children: [
          {
            path: '',
            loadComponent: () => import('./pages/agenda/agenda.page').then((m) => m.AgendaPage),
          },
          {
            path: 'nova',
            canActivate: [schedulingWriteGuard],
            loadComponent: () =>
              import('./pages/agenda/appointment-form.page').then((m) => m.AppointmentFormPage),
          },
          {
            path: 'expediente',
            loadComponent: () =>
              import('./pages/agenda/expediente.page').then((m) => m.ExpedientePage),
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./pages/agenda/appointment-detail.page').then((m) => m.AppointmentDetailPage),
          },
        ],
      },
      {
        path: 'financeiro',
        canActivate: [permissionGuard],
        data: { destination: 'financeiro' },
        loadComponent: () => import('./pages/payments/ledger.page').then((m) => m.LedgerPage),
      },
      {
        path: 'indicadores',
        canActivate: [permissionGuard],
        data: { destination: 'indicadores' },
        loadComponent: () =>
          import('./pages/indicators/indicators.page').then((m) => m.IndicatorsPage),
      },
      {
        path: 'minha-agenda',
        canActivate: [permissionGuard],
        data: { destination: 'minha-agenda', mine: true },
        children: [
          {
            path: '',
            loadComponent: () => import('./pages/agenda/agenda.page').then((m) => m.AgendaPage),
          },
          {
            // Detail under Minha agenda keeps that tab active and back returns to it.
            path: ':id',
            loadComponent: () =>
              import('./pages/agenda/appointment-detail.page').then((m) => m.AppointmentDetailPage),
          },
        ],
      },
      ...destinationRoutes,
    ],
  },
  {
    // Public page of the organization (RF-BUS-01): anonymous, outside the shell and its guards.
    path: 'c/:slug',
    loadComponent: () =>
      import('./pages/public-organization/public-organization.page').then(
        (m) => m.PublicOrganizationPage,
      ),
  },
  { path: '', pathMatch: 'full', redirectTo: 'app' },
  { path: '**', redirectTo: 'app' },
];
