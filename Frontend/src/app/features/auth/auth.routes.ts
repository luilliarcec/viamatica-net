import { Routes } from '@angular/router';

/** Módulo de autenticación (rutas públicas). */
const AUTH_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  {
    path: 'login',
    title: 'Iniciar sesión · Viamatica',
    loadComponent: () => import('./login/login').then((m) => m.Login),
  },
  {
    path: 'forgot-password',
    title: 'Recuperar contraseña · Viamatica',
    loadComponent: () => import('./forgot-password/forgot-password').then((m) => m.ForgotPassword),
  },
  {
    path: 'reset-password',
    title: 'Restablecer contraseña · Viamatica',
    loadComponent: () => import('./reset-password/reset-password').then((m) => m.ResetPassword),
  },
];

export default AUTH_ROUTES;
