import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { MemoryStorage } from '../../../../testing/memory-storage';
import { loginResponse } from '../../../../testing/fixtures';
import { SESSION_STORAGE, SessionStore } from '../../../core/auth/session-store';
import { Login } from './login';

describe('Login', () => {
  let httpMock: HttpTestingController;

  function setValue(host: HTMLElement, name: string, value: string): void {
    const input = host.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`);
    if (!input) {
      throw new Error(`No existe el campo ${name}`);
    }
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function render() {
    const fixture = TestBed.createComponent(Login);
    await fixture.whenStable();
    return { fixture, host: fixture.nativeElement as HTMLElement };
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SESSION_STORAGE, useValue: new MemoryStorage() },
      ],
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('no llama a la API si los campos están vacíos y muestra los errores', async () => {
    const { fixture, host } = await render();

    host.querySelector<HTMLButtonElement>('button[type="submit"]')?.click();
    await fixture.whenStable();

    httpMock.expectNone('/api/auth/login');
    expect(host.textContent).toContain('Este campo es obligatorio.');
  });

  it('no llama a la API si el usuario no cumple el formato', async () => {
    const { fixture, host } = await render();
    setValue(host, 'username', 'caj_01');
    setValue(host, 'password', 'Clave1234');

    host.querySelector<HTMLButtonElement>('button[type="submit"]')?.click();
    await fixture.whenStable();

    httpMock.expectNone('/api/auth/login');
  });

  it('inicia sesión con datos válidos y navega a la bienvenida', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const { fixture, host } = await render();
    setValue(host, 'username', 'cajero01');
    setValue(host, 'password', 'Cajero123');

    host.querySelector<HTMLButtonElement>('button[type="submit"]')?.click();
    const req = httpMock.expectOne('/api/auth/login');
    expect(req.request.body).toEqual({ username: 'cajero01', password: 'Cajero123' });
    req.flush(loginResponse('CAJERO'));
    await fixture.whenStable();

    expect(TestBed.inject(SessionStore).role()).toBe('CAJERO');
    expect(navigate).toHaveBeenCalledWith('/welcome');
  });

  it('muestra el error de la API junto al formulario', async () => {
    const { fixture, host } = await render();
    setValue(host, 'username', 'cajero01');
    setValue(host, 'password', 'Incorrecta1');

    host.querySelector<HTMLButtonElement>('button[type="submit"]')?.click();
    httpMock
      .expectOne('/api/auth/login')
      .flush({ title: 'No autorizado', detail: 'Usuario o contraseña incorrectos.' }, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();

    expect(host.querySelector('[role="alert"]')?.textContent).toContain('Usuario o contraseña incorrectos.');
  });
});
