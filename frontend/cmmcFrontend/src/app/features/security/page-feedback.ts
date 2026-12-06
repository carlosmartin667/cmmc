import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { Observable } from 'rxjs';

export class PageFeedback {
  readonly busy = signal(false);
  readonly error = signal('');
  readonly notice = signal('');

  run<T>(operation: Observable<T>, success: (value: T) => void): void {
    this.busy.set(true);
    this.error.set('');
    this.notice.set('');
    operation.subscribe({
      next: (value) => { this.busy.set(false); success(value); },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(error instanceof HttpErrorResponse && error.status === 403
          ? 'Tu cuenta no tiene permiso para esta operación.'
          : 'No se pudo completar la operación. Revisá los datos y el estado del servicio.');
      },
    });
  }
}
