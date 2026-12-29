import { HttpErrorResponse } from '@angular/common/http';
import { TimeoutError } from 'rxjs';

export function signInFeedback(cause: unknown, mode: string): string {
  const connection = 'No se pudo comunicar con la API de CMMC. Volvé a intentar.';
  const unexpected = 'Ocurrió un error inesperado. Volvé a intentar.';
  if (cause instanceof TimeoutError) return connection;
  if (!(cause instanceof HttpErrorResponse)) return unexpected;

  switch (cause.status) {
    case 0:
    case 502:
    case 504:
      return connection;
    case 401:
      if (mode === 'login') {
        return 'No se pudo iniciar sesión. Revisá tu usuario o correo y tu contraseña.';
      }
      return mode === 'verify'
        ? 'No se pudo verificar el código. Revisalo o volvé a iniciar sesión.'
        : 'Tu sesión expiró. Volvé a iniciar sesión.';
    case 429:
      return 'Demasiados intentos. Volvé a probar en un minuto.';
    default:
      return cause.status >= 500 ? unexpected : 'No se pudo completar la operación. Revisá los datos ingresados.';
  }
}
