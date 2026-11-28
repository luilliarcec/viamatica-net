import { HttpClient, HttpContext, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { MemoryStorage } from '../../../testing/memory-storage';
import { loginResponse } from '../../../testing/fixtures';
import { SESSION_STORAGE, SessionStore } from '../auth/session-store';
import { Notifier } from '../ui/notifier';
import { errorInterceptor } from './error-interceptor';
import { SKIP_ERROR_TOAST } from './http-context';

describe('errorInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let session: SessionStore;
  const notifier = { error: vi.fn(), info: vi.fn(), success: vi.fn() };

  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        { provide: SESSION_STORAGE, useValue: new MemoryStorage() },
        { provide: Notifier, useValue: notifier },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    session = TestBed.inject(SessionStore);
  });

  afterEach(() => httpMock.verify());

  it('ante un 401 cierra la sesión local y navega al login', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    session.start(loginResponse('ADMIN'));

    http.get('/api/users').subscribe({ error: () => undefined });
    httpMock.expectOne('/api/users').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(session.token()).toBeNull();
    expect(navigate).toHaveBeenCalledWith('/auth/login');
    expect(notifier.info).toHaveBeenCalled();
  });

  it('muestra el detalle y los errores por campo del ProblemDetails', () => {
    http.post('/api/clients', {}).subscribe({ error: () => undefined });
    httpMock.expectOne('/api/clients').flush(
      {
        title: 'Validación',
        detail: 'Los datos del cliente no son válidos.',
        errors: { phoneNumber: ['El teléfono debe empezar con 09.'] },
      },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(notifier.error).toHaveBeenCalledWith(
      'Los datos del cliente no son válidos.\n• El teléfono debe empezar con 09.',
    );
  });

  it('no muestra el mensaje global si la petición lo pide', () => {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    http.get('/api/clients/by-identification/0912345678', { context }).subscribe({ error: () => undefined });
    httpMock.expectOne('/api/clients/by-identification/0912345678').flush(null, { status: 404, statusText: 'Not Found' });

    expect(notifier.error).not.toHaveBeenCalled();
  });
});
