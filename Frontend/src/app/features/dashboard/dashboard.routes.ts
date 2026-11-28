import { Routes } from '@angular/router';

/** Módulo de indicadores (solo administrador; el rol se valida en app.routes con roleGuard). */
const DASHBOARD_ROUTES: Routes = [
  {
    path: '',
    title: 'Dashboard · Viamatica',
    loadComponent: () => import('./dashboard').then((m) => m.Dashboard),
  },
];

export default DASHBOARD_ROUTES;
