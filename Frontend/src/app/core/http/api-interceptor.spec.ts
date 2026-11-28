import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MemoryStorage } from '../../../testing/memory-storage';
import { loginResponse } from '../../../testing/fixtures';
import { SESSION_STORAGE, SessionStore } from '../auth/session-store';
import { API_URL } from '../config/api-url';
import { apiInterceptor } from './api-interceptor';

describe('apiInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let session: SessionStore;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: API_URL, useValue: '/api' },
        { provide: SESSION_STORAGE, useValue: new MemoryStorage() },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    session = TestBed.inject(SessionStore);
  });

  afterEach(() => httpMock.verify());

  it('adjunta el token Bearer y las cabeceras comunes a las peticiones de la API', () => {
    session.start(loginResponse('ADMIN'));

    http.get('/api/users').subscribe();
    const req = httpMock.expectOne('/api/users');

    expect(req.request.headers.get('Authorization')).toBe('Bearer token-admin');
    expect(req.request.headers.get('Accept-Language')).toBe('es');
    expect(req.request.headers.get('Accept')).toBe('application/json');
    expect(req.request.headers.get('X-Request-Id')).toMatch(/.+/);
    req.flush([]);
  });

  it('genera un X-Request-Id distinto en cada petición', () => {
    http.get('/api/menu').subscribe();
    http.get('/api/menu').subscribe();
    const [first, second] = httpMock.match('/api/menu');

    expect(first.request.headers.get('X-Request-Id')).not.toBe(second.request.headers.get('X-Request-Id'));
    first.flush([]);
    second.flush([]);
  });

  it('no envía Authorization si no hay sesión', () => {
    http.post('/api/auth/login', {}).subscribe();
    const req = httpMock.expectOne('/api/auth/login');

    expect(req.request.headers.has('Authorization')).toBe(false);
    expect(req.request.headers.get('X-Request-Id')).toMatch(/.+/);
    req.flush({});
  });

  it('no filtra el token a otros orígenes', () => {
    session.start(loginResponse('CAJERO'));

    http.get('https://example.com/data.json').subscribe();
    const req = httpMock.expectOne('https://example.com/data.json');

    expect(req.request.headers.has('Authorization')).toBe(false);
    expect(req.request.headers.has('X-Request-Id')).toBe(false);
    req.flush({});
  });
});
