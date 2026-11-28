import { HttpClient, HttpContext } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { API_URL } from '../config/api-url';
import { SKIP_AUTH_REDIRECT, SKIP_ERROR_TOAST } from '../http/http-context';
import {
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
  ResetPasswordRequest,
  UserProfile,
} from '../models/auth.model';
import { SessionStore } from './session-store';

/** Endpoints de autenticación (`/api/auth`). */
@Service()
export class AuthApi {
  private readonly http = inject(HttpClient);
  private readonly session = inject(SessionStore);
  private readonly baseUrl = `${inject(API_URL)}/auth`;

  login(request: LoginRequest): Observable<LoginResponse> {
    // Un 401 en el login significa credenciales inválidas, no sesión vencida;
    // la pantalla muestra el error junto al formulario.
    const context = new HttpContext().set(SKIP_AUTH_REDIRECT, true).set(SKIP_ERROR_TOAST, true);
    return this.http
      .post<LoginResponse>(`${this.baseUrl}/login`, request, { context })
      .pipe(tap((response) => this.session.start(response)));
  }

  /** Cierra la sesión en el servidor. Si el token ya venció, el cierre local continúa sin avisos. */
  logout(): Observable<void> {
    const context = new HttpContext().set(SKIP_AUTH_REDIRECT, true).set(SKIP_ERROR_TOAST, true);
    return this.http.post<void>(`${this.baseUrl}/logout`, null, { context });
  }

  me(): Observable<UserProfile> {
    return this.http.get<UserProfile>(`${this.baseUrl}/me`);
  }

  forgotPassword(request: ForgotPasswordRequest): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/forgot-password`, request);
  }

  resetPassword(request: ResetPasswordRequest): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/reset-password`, request);
  }
}
