import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MemoryStorage } from '../../../testing/memory-storage';
import { loginResponse } from '../../../testing/fixtures';
import { SESSION_STORAGE, SessionStore } from '../../core/auth/session-store';
import { MenuItem } from '../../core/models/menu.model';
import { Shell } from './shell';

describe('Shell', () => {
  let httpMock: HttpTestingController;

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

  async function renderWithMenu(items: MenuItem[]): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(Shell);
    // Ejecuta los efectos para que el recurso del menú dispare la petición (whenStable esperaría la respuesta).
    TestBed.tick();
    httpMock.expectOne('/api/menu').flush(items);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('construye el menú lateral con las opciones que devuelve la API, en orden', async () => {
    TestBed.inject(SessionStore).start(loginResponse('CAJERO'));
    const host = await renderWithMenu([
      { id: 3, title: 'Clientes', icon: 'pi pi-users', route: '/clients', order: 3 },
      { id: 1, title: 'Inicio', icon: 'home', route: '/welcome', order: 1 },
      { id: 2, title: 'Procesos de caja', icon: 'point_of_sale', route: '/cashier', order: 2 },
    ]);

    const links = [...host.querySelectorAll<HTMLAnchorElement>('mat-nav-list a')];
    const titles = links.map((link) => link.querySelector('[matListItemTitle]')?.textContent?.trim());
    const icons = links.map((link) => link.querySelector('[matListItemIcon]')?.textContent?.trim());
    expect(titles).toEqual(['Inicio', 'Procesos de caja', 'Clientes']);
    expect(icons).toEqual(['home', 'point_of_sale', 'group']);
    expect(links.map((link) => link.getAttribute('href'))).toEqual(['/welcome', '/cashier', '/clients']);
  });

  it('muestra los datos del usuario en la barra superior', async () => {
    TestBed.inject(SessionStore).start(loginResponse('ADMIN'));
    const host = await renderWithMenu([]);

    expect(host.textContent).toContain('Ana Pérez');
    expect(host.textContent).toContain('Administrador');
    expect(host.textContent).toContain('Tu rol no tiene opciones de menú.');
  });
});
