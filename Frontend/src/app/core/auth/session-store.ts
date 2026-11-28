import { InjectionToken, Service, computed, inject, signal } from '@angular/core';
import { RoleCode } from '../models/api.model';
import { AuthUser, LoginResponse } from '../models/auth.model';

interface StoredSession {
  accessToken: string;
  expiresAt: string;
  user: AuthUser;
}

const STORAGE_KEY = 'viamatica.session';

/** Almacenamiento de la sesión. Es inyectable para poder sustituirlo en las pruebas. */
export const SESSION_STORAGE = new InjectionToken<Storage | null>('SESSION_STORAGE', {
  providedIn: 'root',
  factory: () => (typeof sessionStorage === 'undefined' ? null : sessionStorage),
});

/**
 * Estado de la sesión del usuario (token y datos básicos) basado en signals.
 * El token se guarda en sessionStorage: se borra al cerrar la pestaña.
 */
@Service()
export class SessionStore {
  private readonly storage = inject(SESSION_STORAGE);
  private readonly session = signal<StoredSession | null>(this.restore());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.accessToken ?? null);
  readonly role = computed<RoleCode | null>(() => this.session()?.user.role.code ?? null);
  readonly displayName = computed(() => {
    const user = this.user();
    return user ? `${user.firstName} ${user.lastName}`.trim() || user.username : '';
  });

  /** Indica si hay una sesión vigente (con token y sin expirar). */
  isAuthenticated(now: Date = new Date()): boolean {
    const session = this.session();
    if (!session) {
      return false;
    }
    if (this.isExpired(session, now)) {
      this.clear();
      return false;
    }
    return true;
  }

  hasAnyRole(roles: readonly RoleCode[]): boolean {
    const role = this.role();
    return role !== null && roles.includes(role);
  }

  start(response: LoginResponse): void {
    const session: StoredSession = {
      accessToken: response.accessToken,
      expiresAt: response.expiresAt,
      user: response.user,
    };
    this.session.set(session);
    this.write(session);
  }

  updateUser(user: AuthUser): void {
    const current = this.session();
    if (!current) {
      return;
    }
    const next = { ...current, user };
    this.session.set(next);
    this.write(next);
  }

  clear(): void {
    this.session.set(null);
    try {
      this.storage?.removeItem(STORAGE_KEY);
    } catch {
      // El almacenamiento puede no estar disponible (modo privado); la sesión en memoria ya se limpió.
    }
  }

  private isExpired(session: StoredSession, now: Date): boolean {
    const expiresAt = Date.parse(session.expiresAt);
    return Number.isNaN(expiresAt) || expiresAt <= now.getTime();
  }

  private restore(): StoredSession | null {
    try {
      const raw = this.storage?.getItem(STORAGE_KEY);
      if (!raw) {
        return null;
      }
      const parsed = JSON.parse(raw) as Partial<StoredSession>;
      return parsed.accessToken && parsed.expiresAt && parsed.user ? (parsed as StoredSession) : null;
    } catch {
      return null;
    }
  }

  private write(session: StoredSession): void {
    try {
      this.storage?.setItem(STORAGE_KEY, JSON.stringify(session));
    } catch {
      // Sin almacenamiento la sesión vive solo en memoria.
    }
  }
}
