import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/auth/auth-guards';

/**
 * Rutas raíz: cada funcionalidad es un módulo cargado de forma diferida con `loadChildren`.
 * `canMatch` impide incluso descargar el módulo si no hay sesión o el rol no corresponde.
 */
export const routes: Routes = [
  {
    path: 'auth',
    canMatch: [guestGuard],
    loadChildren: () => import('./features/auth/auth.routes'),
  },
  {
    path: '',
    canMatch: [authGuard],
    loadComponent: () => import('./layout/shell/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'welcome' },
      {
        path: 'welcome',
        loadChildren: () => import('./features/welcome/welcome.routes'),
      },
      {
        path: 'dashboard',
        canMatch: [roleGuard],
        data: { roles: ['ADMIN'] },
        loadChildren: () => import('./features/dashboard/dashboard.routes'),
      },
      {
        path: 'users',
        canMatch: [roleGuard],
        data: { roles: ['ADMIN', 'GESTOR'] },
        loadChildren: () => import('./features/users/users.routes'),
      },
      {
        path: 'cashes',
        canMatch: [roleGuard],
        data: { roles: ['ADMIN', 'GESTOR'] },
        loadChildren: () => import('./features/cashes/cashes.routes'),
      },
      {
        path: 'turns',
        canMatch: [roleGuard],
        data: { roles: ['GESTOR'] },
        loadChildren: () => import('./features/turns/turns.routes'),
      },
      {
        path: 'cashier',
        canMatch: [roleGuard],
        data: { roles: ['CAJERO'] },
        loadChildren: () => import('./features/cashier/cashier.routes'),
      },
      {
        path: 'clients',
        canMatch: [roleGuard],
        data: { roles: ['CAJERO'] },
        loadChildren: () => import('./features/clients/clients.routes'),
      },
      // Ruta privada desconocida o de otro rol: vuelve a la bienvenida.
      { path: '**', redirectTo: 'welcome' },
    ],
  },
  { path: '**', redirectTo: '' },
];
