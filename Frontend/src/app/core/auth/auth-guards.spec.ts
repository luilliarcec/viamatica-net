import { TestBed } from '@angular/core/testing';
import { CanMatchFn, Route, Router, UrlSegment, UrlTree, provideRouter } from '@angular/router';
import { MemoryStorage } from '../../../testing/memory-storage';
import { loginResponse } from '../../../testing/fixtures';
import { RoleCode } from '../models/api.model';
import { authGuard, guestGuard, roleGuard } from './auth-guards';
import { SESSION_STORAGE, SessionStore } from './session-store';

describe('auth guards', () => {
  let session: SessionStore;
  let router: Router;
  const segments: UrlSegment[] = [];
  const snapshot = {} as Parameters<CanMatchFn>[2];

  function run(guard: CanMatchFn, route: Route = {}): boolean | UrlTree {
    return TestBed.runInInjectionContext(() => guard(route, segments, snapshot)) as boolean | UrlTree;
  }

  function urlOf(result: boolean | UrlTree): string {
    return result instanceof UrlTree ? router.serializeUrl(result) : String(result);
  }

  function signIn(role: RoleCode): void {
    session.start(loginResponse(role));
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SESSION_STORAGE, useValue: new MemoryStorage() }],
    });
    session = TestBed.inject(SessionStore);
    router = TestBed.inject(Router);
  });

  describe('authGuard', () => {
    it('redirige al login cuando no hay sesión', () => {
      expect(urlOf(run(authGuard))).toBe('/auth/login');
    });

    it('permite el acceso con una sesión vigente', () => {
      signIn('CAJERO');
      expect(run(authGuard)).toBe(true);
    });

    it('trata una sesión vencida como cerrada y limpia el estado', () => {
      session.start(loginResponse('ADMIN', -1000));
      expect(urlOf(run(authGuard))).toBe('/auth/login');
      expect(session.token()).toBeNull();
    });
  });

  describe('guestGuard', () => {
    it('permite ver el login sin sesión', () => {
      expect(run(guestGuard)).toBe(true);
    });

    it('envía a la bienvenida si ya hay sesión', () => {
      signIn('GESTOR');
      expect(urlOf(run(guestGuard))).toBe('/welcome');
    });
  });

  describe('roleGuard', () => {
    const adminOnly: Route = { path: 'dashboard', data: { roles: ['ADMIN'] } };

    it('permite el módulo al rol autorizado', () => {
      signIn('ADMIN');
      expect(run(roleGuard, adminOnly)).toBe(true);
    });

    it('redirige a la bienvenida si el rol no está autorizado', () => {
      signIn('CAJERO');
      expect(urlOf(run(roleGuard, adminOnly))).toBe('/welcome');
    });

    it('redirige al login si no hay sesión', () => {
      expect(urlOf(run(roleGuard, adminOnly))).toBe('/auth/login');
    });

    it('acepta varios roles', () => {
      signIn('GESTOR');
      expect(run(roleGuard, { data: { roles: ['ADMIN', 'GESTOR'] } })).toBe(true);
    });
  });
});
