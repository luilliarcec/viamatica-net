import { Routes } from '@angular/router';

/** Módulo de usuarios (ADMIN y GESTOR; el rol se valida en app.routes con roleGuard). */
const USERS_ROUTES: Routes = [
  {
    path: '',
    title: 'Usuarios · Viamatica',
    loadComponent: () => import('./user-list/user-list').then((m) => m.UserList),
  },
];

export default USERS_ROUTES;
