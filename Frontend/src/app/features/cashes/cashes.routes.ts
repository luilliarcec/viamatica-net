import { Routes } from '@angular/router';

/** Módulo de cajas y asignación de cajeros (ADMIN y GESTOR; el rol se valida en app.routes). */
const CASHES_ROUTES: Routes = [
  {
    path: '',
    title: 'Cajas · Viamatica',
    loadComponent: () => import('./cash-list/cash-list').then((m) => m.CashList),
  },
];

export default CASHES_ROUTES;
