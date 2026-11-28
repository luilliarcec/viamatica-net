import { TestBed } from '@angular/core/testing';
import { MemoryStorage } from '../../../testing/memory-storage';
import { loginResponse } from '../../../testing/fixtures';
import { SESSION_STORAGE, SessionStore } from './session-store';

describe('SessionStore', () => {
  let storage: MemoryStorage;

  function createStore(): SessionStore {
    return TestBed.inject(SessionStore);
  }

  beforeEach(() => {
    storage = new MemoryStorage();
    TestBed.configureTestingModule({ providers: [{ provide: SESSION_STORAGE, useValue: storage }] });
  });

  it('guarda la sesión y expone el rol y el nombre', () => {
    const store = createStore();
    store.start(loginResponse('GESTOR'));

    expect(store.isAuthenticated()).toBe(true);
    expect(store.role()).toBe('GESTOR');
    expect(store.displayName()).toBe('Ana Pérez');
    expect(storage.getItem('viamatica.session')).toContain('token-gestor');
  });

  it('restaura la sesión guardada al crearse', () => {
    storage.setItem('viamatica.session', JSON.stringify(loginResponse('CAJERO')));
    const store = createStore();

    expect(store.token()).toBe('token-cajero');
    expect(store.hasAnyRole(['CAJERO'])).toBe(true);
  });

  it('ignora datos guardados corruptos', () => {
    storage.setItem('viamatica.session', '{no es json');
    expect(createStore().isAuthenticated()).toBe(false);
  });

  it('limpia memoria y almacenamiento al cerrar sesión', () => {
    const store = createStore();
    store.start(loginResponse('ADMIN'));
    store.clear();

    expect(store.user()).toBeNull();
    expect(storage.getItem('viamatica.session')).toBeNull();
  });
});
