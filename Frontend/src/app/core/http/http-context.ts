import { HttpContextToken } from '@angular/common/http';

/** No mostrar el mensaje de error global (la pantalla maneja el error, p. ej. un 404 esperado). */
export const SKIP_ERROR_TOAST = new HttpContextToken<boolean>(() => false);

/** No cerrar la sesión ante un 401 (p. ej. credenciales inválidas en el login). */
export const SKIP_AUTH_REDIRECT = new HttpContextToken<boolean>(() => false);

/** No mostrar la barra de carga global (peticiones en segundo plano). */
export const SKIP_LOADING = new HttpContextToken<boolean>(() => false);
