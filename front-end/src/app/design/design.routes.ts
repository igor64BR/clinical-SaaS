import type { Routes } from '@angular/router';

/** Dev-only showcase. Production builds swap this file for design.routes.prod.ts (angular.json). */
export const designRoutes: Routes = [
  {
    path: 'design',
    loadComponent: () => import('./design.page').then((m) => m.DesignPage),
  },
];
