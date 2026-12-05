import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { CMMC_REQUEST } from '../interceptors/api-errors';

export type Availability = 'available' | 'unavailable';
export type ServiceState = Availability | 'unknown';

export interface SystemStatusResponse {
  readonly api: Availability;
  readonly database: Availability;
  readonly overall: Availability;
  readonly checkedAtUtc: string;
}

@Injectable({ providedIn: 'root' })
export class SystemApi {
  private readonly http = inject(HttpClient);

  check() {
    return this.http.get<SystemStatusResponse>(environment.apiBaseUrl + '/system/status', {
      context: new HttpContext().set(CMMC_REQUEST, true),
      headers: { Accept: 'application/json' },
    });
  }
}
