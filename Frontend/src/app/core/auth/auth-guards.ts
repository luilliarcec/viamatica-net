import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { RoleCode } from '../models/api.model';
import { SessionStore } from './session-store';

export const LOGIN_URL = '/auth/login';
export const HOME_URL = '/welcome';

/** Rutas privadas: requiere sesión vigente; si no, lleva al inicio de sesión. */
export const authGuard: CanMatchFn = () => {
  const session = inject(SessionStore);
  return session.isAuthenticated() ? true : inject(Router).parseUrl(LOGIN_URL);
};

/** Rutas públicas de autenticación: si ya hay sesión, lleva a la bienvenida. */
export const guestGuard: CanMatchFn = () => {
  const session = inject(SessionStore);
  return session.isAuthenticated() ? inject(Router).parseUrl(HOME_URL) : true;
};

/**
 * Rutas por rol: lee `data.roles` de la ruta. Sin sesión lleva al login; con un rol
 * no permitido lleva a la bienvenida sin cargar el módulo.
 */
export const roleGuard: CanMatchFn = (route) => {
  const session = inject(SessionStore);
  const router = inject(Router);
  if (!session.isAuthenticated()) {
    return router.parseUrl(LOGIN_URL);
  }
  const roles = (route.data?.['roles'] as readonly RoleCode[] | undefined) ?? [];
  return roles.length === 0 || session.hasAnyRole(roles) ? true : router.parseUrl(HOME_URL);
};
