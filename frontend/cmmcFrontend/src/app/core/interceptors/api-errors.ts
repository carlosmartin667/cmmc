import { HttpContextToken, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError, timeout, TimeoutError } from 'rxjs';

export const CMMC_REQUEST = new HttpContextToken(() => false);

export class ApiFailure extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'ApiFailure';
  }
}

export const apiErrors: HttpInterceptorFn = (request, next) => {
  const response = next(request);
  if (!request.context.get(CMMC_REQUEST)) return response;

  return response.pipe(
    timeout({ first: 6000 }),
    catchError((error: unknown) => {
      if (error instanceof TimeoutError) {
        return throwError(() => new ApiFailure('La API superó el tiempo de espera de 6 segundos.'));
      }
      if (error instanceof HttpErrorResponse && error.status === 0) {
        return throwError(() => new ApiFailure('No se pudo conectar con la API.'));
      }
      return throwError(() => new ApiFailure('La API no devolvió una respuesta válida.'));
    }),
  );
};
