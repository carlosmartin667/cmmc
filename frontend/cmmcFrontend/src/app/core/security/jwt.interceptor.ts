import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

const anonymous = new Set([
  'login', 'refresh', '2fa/verify', 'forgot-password', 'reset-password', 'confirm-email',
]);

export const jwtInterceptor: HttpInterceptorFn = (request, next) => {
  const prefix = environment.apiBaseUrl + '/';
  if (!request.url.startsWith(prefix)) return next(request);
  const path = request.url.slice(prefix.length).split('?')[0];
  if (path.startsWith('auth/') && anonymous.has(path.slice(5))) return next(request);

  const auth = inject(AuthService);
  const original = auth.token();
  const authorized = (token: string) =>
    request.clone({ setHeaders: { Authorization: 'Bearer ' + token }, transferCache: false });
  if (!original) return next(request);

  return next(authorized(original)).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) return throwError(() => error);
      const current = auth.token();
      if (current && current !== original) return next(authorized(current));
      return auth.refresh().pipe(
        switchMap((grant) => {
          if (grant) return next(authorized(grant.accessToken));
          auth.expired();
          return throwError(() => error);
        }),
      );
    }),
  );
};
