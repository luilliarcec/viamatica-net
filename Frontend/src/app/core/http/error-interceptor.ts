import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { LOGIN_URL } from '../auth/auth-guards';
import { SessionStore } from '../auth/session-store';
import { Notifier } from '../ui/notifier';
import { SKIP_AUTH_REDIRECT, SKIP_ERROR_TOAST } from './http-context';
import { describeHttpError } from './problem-details';

/**
 * Manejo centralizado de errores HTTP:
 * - 401: cierra la sesión local y lleva al inicio de sesión con un aviso.
 * - Resto: muestra el ProblemDetails de la API (detalle y errores por campo).
 * El error se vuelve a lanzar para que la pantalla pueda reaccionar.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notifier = inject(Notifier);
  const session = inject(SessionStore);
  const router = inject(Router);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) {
        return throwError(() => error);
      }

      if (error.status === 401 && !req.context.get(SKIP_AUTH_REDIRECT)) {
        const hadSession = session.token() !== null;
        session.clear();
        if (hadSession) {
          notifier.info('Tu sesión expiró o fue cerrada. Inicia sesión nuevamente.');
        }
        void router.navigateByUrl(LOGIN_URL);
        return throwError(() => error);
      }

      if (!req.context.get(SKIP_ERROR_TOAST)) {
        notifier.error(describeHttpError(error));
      }
      return throwError(() => error);
    }),
  );
};
