import { Routes } from '@angular/router';

/** Módulo de procesos de caja (CAJERO; el rol se valida en app.routes). */
const CASHIER_ROUTES: Routes = [
  {
    path: '',
    title: 'Procesos de caja · Viamatica',
    loadComponent: () => import('./cashier-desk/cashier-desk').then((m) => m.CashierDesk),
  },
];

export default CASHIER_ROUTES;
