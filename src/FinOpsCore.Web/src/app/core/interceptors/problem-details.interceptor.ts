import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ToastService } from '../services/toast.service';

interface ProblemDetailsPayload {
  title?: unknown;
  detail?: unknown;
  status?: unknown;
}

export const problemDetailsInterceptor: HttpInterceptorFn = (req, next) => {
  const toastService = inject(ToastService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const { title, detail } = extractProblemDetails(error);
        toastService.showError(title, detail);
      }
      return throwError(() => error);
    }),
  );
};

function extractProblemDetails(error: HttpErrorResponse): { title: string; detail?: string } {
  const body = error.error;

  if (body && typeof body === 'object') {
    const payload = body as ProblemDetailsPayload;
    const title =
      typeof payload.title === 'string' && payload.title.trim().length > 0
        ? payload.title.trim()
        : fallbackTitle(error);
    const detail =
      typeof payload.detail === 'string' && payload.detail.trim().length > 0
        ? payload.detail.trim()
        : undefined;
    return { title, detail };
  }

  if (typeof body === 'string' && body.trim().length > 0) {
    return { title: fallbackTitle(error), detail: body.trim() };
  }

  return {
    title: fallbackTitle(error),
    detail: error.message || undefined,
  };
}

function fallbackTitle(error: HttpErrorResponse): string {
  return error.status > 0 ? `Request failed (${error.status})` : 'Network error';
}
