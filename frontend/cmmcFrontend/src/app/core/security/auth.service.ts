import { HttpClient, HttpHeaders } from '@angular/common/http';
import { isPlatformBrowser } from '@angular/common';
import { computed, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import {
  catchError, defer, finalize, firstValueFrom, from, map, Observable, of, shareReplay, switchMap,
  tap, timeout,
} from 'rxjs';
import { Router } from '@angular/router';
import { environment } from '../../../environments/environment';

export interface Profile {
  readonly id: string;
  readonly userName: string;
  readonly email: string;
  readonly firstName: string;
  readonly lastName: string;
  readonly emailConfirmed: boolean;
  readonly twoFactorEnabled: boolean;
  readonly mustChangePassword: boolean;
  readonly roles: readonly string[];
  readonly permissions: readonly string[];
}

export interface AccessGrant {
  readonly accessToken: string;
  readonly expiresAtUtc: string;
  readonly mustChangePassword: boolean;
}

export interface Challenge {
  readonly challenge: string;
}

const csrfHeaders = new HttpHeaders({ 'X-CMMC-CSRF': '1' });

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly access = signal<AccessGrant | null>(null);
  private readonly current = signal<Profile | null>(null);
  private refreshRequest: Observable<AccessGrant | null> | null = null;
  private restoreRequest: Observable<Profile | null> | null = null;
  private generation = 0;

  readonly profile = this.current.asReadonly();
  readonly token = computed(() => this.access()?.accessToken ?? null);
  readonly mustChangePassword = computed(() => this.access()?.mustChangePassword ?? false);
  readonly challenge = signal<string | null>(null);

  login(login: string, password: string, remember: boolean) {
    return this.authPost<AccessGrant | Challenge>('login', { login, password, remember }).pipe(
      switchMap((result) => {
        if ('challenge' in result) {
          this.challenge.set(result.challenge);
          return of(null);
        }

        return this.establish(result);
      }),
    );
  }

  verify(code: string, recovery: boolean) {
    const challenge = this.challenge();
    if (!challenge) return of(null);
    return this.authPost<AccessGrant>('2fa/verify', { code, recovery, challenge }).pipe(
      switchMap((grant) => this.establish(grant)),
    );
  }

  restore(): Observable<Profile | null> {
    if (!this.browser) return of(null);
    if (this.current()) return of(this.current());
    if (this.restoreRequest) return this.restoreRequest;

    this.restoreRequest = this.refresh().pipe(
      switchMap((grant) => (grant ? this.loadProfile() : of(null))),
      catchError(() => {
        this.clear();
        return of(null);
      }),
      finalize(() => (this.restoreRequest = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.restoreRequest;
  }

  refresh(): Observable<AccessGrant | null> {
    if (!this.browser) return of(null);
    if (this.refreshRequest) return this.refreshRequest;
    const generation = this.generation;
    const send = () => this.authPost<AccessGrant>('refresh', {});
    const operation = defer(() =>
      navigator.locks
        ? from(navigator.locks.request('cmmc-session-refresh', () => firstValueFrom(send())))
        : send(),
    );
    this.refreshRequest = operation.pipe(
      map((grant) => {
        if (generation !== this.generation) return null;
        this.access.set(grant);
        return grant;
      }),
      catchError(() => {
        if (generation === this.generation) this.clear();
        return of(null);
      }),
      finalize(() => (this.refreshRequest = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.refreshRequest;
  }

  logout(all = false) {
    return this.authPost<void>(all ? 'logout-all' : 'logout', {}).pipe(
      tap(() => {
        this.clear();
        void this.router.navigateByUrl('/ingresar');
      }),
    );
  }

  expired(): void {
    this.clear();
    void this.router.navigateByUrl('/sesion-expirada');
  }

  clear(): void {
    this.generation++;
    this.access.set(null);
    this.current.set(null);
    this.challenge.set(null);
  }

  loadProfile() {
    return this.http.get<Profile>(environment.apiBaseUrl + '/auth/me', { transferCache: false }).pipe(
      tap((profile) => this.current.set(profile)),
    );
  }

  authPost<T>(endpoint: string, data: object) {
    return this.http.post<T>(environment.apiBaseUrl + '/auth/' + endpoint, data, {
      headers: csrfHeaders,
      withCredentials: true,
      transferCache: false,
    }).pipe(timeout(12000));
  }

  private establish(grant: AccessGrant) {
    this.generation++;
    this.challenge.set(null);
    this.access.set(grant);
    return this.loadProfile();
  }
}

@Injectable({ providedIn: 'root' })
export class PermissionService {
  private readonly auth = inject(AuthService);

  allows(code: string): boolean {
    return this.auth.profile()?.permissions.includes(code) ?? false;
  }

  any(codes: readonly string[]): boolean {
    return codes.some((code) => this.allows(code));
  }
}
