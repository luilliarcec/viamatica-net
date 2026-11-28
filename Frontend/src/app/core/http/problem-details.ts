import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from '../models/api.model';

const STATUS_MESSAGES: Record<number, string> = {
  0: 'No se pudo conectar con el servidor. Verifica tu conexión.',
  400: 'Los datos enviados no son válidos.',
  401: 'Tu sesión no es válida. Inicia sesión nuevamente.',
  403: 'No tienes permisos para realizar esta acción.',
  404: 'El recurso solicitado no existe.',
  409: 'La operación entra en conflicto con el estado actual.',
  500: 'Ocurrió un error inesperado en el servidor.',
};

function isProblemDetails(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null && ('title' in value || 'detail' in value || 'errors' in value);
}

/** Extrae el ProblemDetails de un error HTTP, si la API lo envió. */
export function readProblem(error: HttpErrorResponse): ProblemDetails | null {
  return isProblemDetails(error.error) ? error.error : null;
}

/** Arma un mensaje legible con el detalle y los errores de validación por campo. */
export function describeHttpError(error: HttpErrorResponse): string {
  const problem = readProblem(error);
  const fallback = STATUS_MESSAGES[error.status] ?? STATUS_MESSAGES[500];
  if (!problem) {
    return fallback;
  }

  const headline = problem.detail || problem.title || fallback;
  const fieldErrors = Object.values(problem.errors ?? {}).flat();
  const uniqueFieldErrors = [...new Set(fieldErrors)].filter((message) => message !== headline);
  return uniqueFieldErrors.length > 0
    ? [headline, ...uniqueFieldErrors.map((message) => `• ${message}`)].join('\n')
    : headline;
}
