import { Routes } from '@angular/router';

/** Módulo de bienvenida (todos los roles). */
const WELCOME_ROUTES: Routes = [
  {
    path: '',
    title: 'Inicio · Viamatica',
    loadComponent: () => import('./welcome').then((m) => m.Welcome),
  },
];

export default WELCOME_ROUTES;
