import { HttpHandlerFn, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { SessionStore } from '../auth/session-store';
import { API_URL } from '../config/api-url';

/** Genera un identificador único por petición para correlacionarla con los logs del backend. */
export function createRequestId(): string {
  return globalThis.crypto?.randomUUID?.() ?? `${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

/**
 * Adjunta a toda petición dirigida a la API el JWT (Bearer), un `X-Request-Id`
 * y las cabeceras comunes. Las peticiones a otros orígenes no reciben el token.
 */
export const apiInterceptor: HttpInterceptorFn = (req: HttpRequest<unknown>, next: HttpHandlerFn) => {
  const apiUrl = inject(API_URL);
  if (!req.url.startsWith(apiUrl)) {
    return next(req);
  }

  const token = inject(SessionStore).token();
  const headers: Record<string, string> = {
    Accept: 'application/json',
    'Accept-Language': 'es',
    'X-Request-Id': createRequestId(),
  };
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  return next(req.clone({ setHeaders: headers }));
};
