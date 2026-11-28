import { Routes } from '@angular/router';

/** Módulo de asignación de turnos por caja (GESTOR; el rol se valida en app.routes). */
const TURNS_ROUTES: Routes = [
  {
    path: '',
    title: 'Turnos · Viamatica',
    loadComponent: () => import('./turn-list/turn-list').then((m) => m.TurnList),
  },
];

export default TURNS_ROUTES;
