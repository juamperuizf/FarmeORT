import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AUTH_REQUIRED } from './auth-context';
import { SessionStore } from './services/session.store';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const sessions = inject(SessionStore);
  const router = inject(Router);
  const apiUrl = environment.apiUrl.replace(/\/$/, '');
  const isApiRequest = request.url === apiUrl || request.url.startsWith(`${apiUrl}/`);
  const session = sessions.current;

  if (!isApiRequest || !session) {
    return next(request);
  }

  const authenticated = request.clone({
    setHeaders: { Authorization: `Bearer ${session.token}` },
  });

  return next(authenticated).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        request.context.get(AUTH_REQUIRED) &&
        sessions.current?.token === session.token
      ) {
        sessions.clear();
        void router.navigate(['/login'], {
          queryParams: { expired: true, returnUrl: router.url },
        });
      }
      return throwError(() => error);
    }),
  );
};
