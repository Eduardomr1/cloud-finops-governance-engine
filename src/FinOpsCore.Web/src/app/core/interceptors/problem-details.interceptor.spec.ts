import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ToastService } from '../services/toast.service';
import { problemDetailsInterceptor } from './problem-details.interceptor';

describe('problemDetailsInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let toastService: ToastService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    toastService = TestBed.inject(ToastService);
  });

  afterEach(() => httpMock.verify());

  it('should extract RFC 7807 title and detail and trigger ToastService.showError', () => {
    let caughtError = false;
    http.get('/api/v1/budgets').subscribe({
      error: () => {
        caughtError = true;
      },
    });

    const req = httpMock.expectOne('/api/v1/budgets');
    req.flush(
      {
        type: 'https://httpstatuses.io/400',
        title: 'Invalid FOCUS CSV',
        status: 400,
        detail: 'Missing required column BilledCost.',
      },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(caughtError).toBeTrue();
    const toasts = toastService.toasts();
    expect(toasts.length).toBe(1);
    expect(toasts[0].type).toBe('error');
    expect(toasts[0].title).toBe('Invalid FOCUS CSV');
    expect(toasts[0].detail).toBe('Missing required column BilledCost.');
  });

  it('should fall back to HTTP status message when ProblemDetails payload is absent', () => {
    let caughtError = false;
    http.get('/api/v1/costs/summary').subscribe({
      error: () => {
        caughtError = true;
      },
    });

    const req = httpMock.expectOne('/api/v1/costs/summary');
    req.flush('Server unavailable', { status: 503, statusText: 'Service Unavailable' });

    expect(caughtError).toBeTrue();
    const toasts = toastService.toasts();
    expect(toasts.length).toBe(1);
    expect(toasts[0].type).toBe('error');
    expect(toasts[0].title).toBe('Request failed (503)');
    expect(toasts[0].detail).toBe('Server unavailable');
  });
});
