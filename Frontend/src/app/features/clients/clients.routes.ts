import { Routes } from '@angular/router';

/** Módulo de mantenimiento de clientes (CAJERO; el rol se valida en app.routes). */
const CLIENTS_ROUTES: Routes = [
  {
    path: '',
    title: 'Clientes · Viamatica',
    loadComponent: () => import('./client-list/client-list').then((m) => m.ClientList),
  },
];

export default CLIENTS_ROUTES;
