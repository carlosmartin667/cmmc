import { computed, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, defer, finalize, map, of, Subject, switchMap, takeUntil } from 'rxjs';
import { ApiFailure } from '../interceptors/api-errors';
import { Availability, ServiceState, SystemApi } from './system-api';

export interface CheckResult {
  readonly api: Availability;
  readonly database: ServiceState;
  readonly overall: Availability;
  readonly checkedAtUtc: string;
  readonly durationMs: number;
  readonly error: string | null;
}

@Injectable({ providedIn: 'root' })
export class SystemMonitor {
  private readonly api = inject(SystemApi);
  private readonly requests = new Subject<void>();
  private readonly cancellations = new Subject<void>();
  private readonly historyState = signal<readonly CheckResult[]>([]);
  private readonly pending = signal(false);

  readonly history = this.historyState.asReadonly();
  readonly loading = this.pending.asReadonly();
  readonly latest = computed(() => this.history()[0] ?? null);

  constructor() {
    this.requests.pipe(
      switchMap(() => this.measure()),
      takeUntilDestroyed(),
    ).subscribe((result) => this.historyState.update((history) => [result, ...history].slice(0, 5)));
  }

  refresh(): void {
    this.requests.next();
  }

  cancel(): void {
    this.cancellations.next();
  }

  private measure() {
    return defer(() => {
      const start = performance.now();
      this.pending.set(true);
      const elapsed = () => Math.round(performance.now() - start);

      return this.api.check().pipe(
        map((response): CheckResult => ({ ...response, durationMs: elapsed(), error: null })),
        catchError((error: unknown) => of<CheckResult>({
          api: 'unavailable',
          database: 'unknown',
          overall: 'unavailable',
          checkedAtUtc: new Date().toISOString(),
          durationMs: elapsed(),
          error: error instanceof ApiFailure ? error.message : 'La comprobación no se pudo completar.',
        })),
        takeUntil(this.cancellations),
        finalize(() => this.pending.set(false)),
      );
    });
  }
}
