import {
  HttpClient,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PLATFORM_ID } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom, TimeoutError } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService, PermissionService, Profile } from './auth.service';
import { jwtInterceptor } from './jwt.interceptor';
import { signInFeedback } from '../../features/auth/sign-in-feedback';

const profile: Profile = {
  id: '01',
  userName: 'test',
  email: 'test@example.test',
  firstName: 'Dev',
  lastName: 'Test',
  roles: ['VIEWER'],
  permissions: ['Sessions.ReadOwn'],
  mustChangePassword: true,
  twoFactorEnabled: false,
};

function grant() {
  return {
    accessToken: crypto.randomUUID(),
    expiresAtUtc: new Date(Date.now() + 60000).toISOString(),
    mustChangePassword: true,
  };
}

describe('Sesión del panel', () => {
  let http: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([jwtInterceptor])),
        provideHttpClientTesting(),
        { provide: Router, useValue: { navigateByUrl: vi.fn() } },
      ],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('ignora la renovación fallida si se inició una nueva sesión durante la espera', async () => {
    expect(auth.mustChangePassword()).toBe(false);
    const pending = firstValueFrom(auth.refresh());
    const request = http.expectOne('/api/auth/refresh');
    await signedIn();
    request.flush({}, { status: 401, statusText: 'Expired' });
    expect(await pending).toBeNull();
    expect(auth.profile()).toEqual(profile);
    expect(auth.token()).toBeTruthy();
  });

  it('serializa la renovación entre pestañas y reutiliza el perfil ya cargado', async () => {
    const lock = vi.fn(async (_key: string, task: () => Promise<unknown>) => task());
    const original = Object.getOwnPropertyDescriptor(navigator, 'locks');
    Object.defineProperty(navigator, 'locks', { configurable: true, value: { request: lock } });
    try {
      const first = firstValueFrom(auth.restore());
      http.expectOne('/api/auth/refresh').flush(grant());
      await new Promise<void>((resolve) => setTimeout(resolve, 0));
      http.expectOne('/api/auth/me').flush(profile);
      expect(await first).toEqual(profile);
      expect(await firstValueFrom(auth.restore())).toEqual(profile);
      expect(lock).toHaveBeenCalledOnce();
    } finally {
      if (original) Object.defineProperty(navigator, 'locks', original);
      else Reflect.deleteProperty(navigator, 'locks');
    }
  });

  it('permite acceso anónimo a la autenticación y rechaza un desafío ausente', async () => {
    const client = TestBed.inject(HttpClient);
    expect(await firstValueFrom(auth.verify('', true))).toBeNull();
    for (const url of [
      '/api/auth/login',
      '/api/auth/refresh',
      '/api/auth/2fa/verify',
      '/api/auth/me',
      '/api/audit',
    ]) {
      const response = firstValueFrom(client.post(url, {}));
      const request = http.expectOne(url);
      expect(request.request.headers.has('Authorization')).toBe(false);
      request.flush(null);
      await response;
    }
  });

  async function signedIn() {
    const signed = firstValueFrom(auth.login('test', crypto.randomUUID(), false));
    http.expectOne('/api/auth/login').flush(grant());
    http.expectOne('/api/auth/me').flush(profile);
    await signed;
    return TestBed.inject(HttpClient);
  }

  it('evita filtrar el JWT a otros orígenes y deja pasar errores sin renovar', async () => {
    const client = await signedIn();
    const external = firstValueFrom(client.get('https://example.test/api/status'));
    const request = http.expectOne('https://example.test/api/status');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
    await external;
    const denied = firstValueFrom(client.get('/api/users'));
    http.expectOne('/api/users').flush({}, { status: 403, statusText: 'Forbidden' });
    await expect(denied).rejects.toMatchObject({ status: 403 });
  });

  it('reintenta una sola vez si el JWT venció y reutiliza la renovación concurrente', async () => {
    const client = await signedIn();
    const users = firstValueFrom(client.get('/api/users'));
    const roles = firstValueFrom(client.get('/api/roles'));
    const rolesRequest = http.expectOne('/api/roles');
    const renewed = grant();
    const expired = { status: 401, statusText: 'Unauthorized' };
    http.expectOne('/api/users').flush({}, expired);
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    http.expectOne('/api/auth/refresh').flush(renewed);
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    rolesRequest.flush({}, expired);
    for (const path of ['users', 'roles']) {
      const retry = http.expectOne('/api/' + path);
      expect(retry.request.headers.get('Authorization')).toBe('Bearer ' + renewed.accessToken);
      retry.flush([]);
    }
    expect(await Promise.all([users, roles])).toEqual([[], []]);
  });

  it('restaura una vez y termina la sesión global con CSRF', async () => {
    const restore = auth.restore();
    expect(auth.restore()).toBe(restore);
    const initial = firstValueFrom(restore);
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    http.expectOne('/api/auth/refresh').flush(grant());
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    http.expectOne('/api/auth/me').flush(profile);
    expect(await initial).toEqual(profile);
    const end = firstValueFrom(auth.logout(true));
    const request = http.expectOne('/api/auth/logout-all');
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.headers.get('X-CMMC-CSRF')).toBe('1');
    request.flush(null);
    await end;
    expect(auth.profile()).toBeNull();
    expect(auth.token()).toBeNull();
  });

  it('cierra localmente la sesión y redirige tras una renovación rechazada', async () => {
    const client = await signedIn();
    const result = firstValueFrom(client.get('/api/users'));
    const rejected = { status: 401, statusText: 'Unauthorized' };
    http.expectOne('/api/users').flush({}, rejected);
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    http.expectOne('/api/auth/refresh').flush({}, rejected);
    await expect(result).rejects.toMatchObject({ status: 401 });
    expect(auth.token()).toBeNull();
    expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/sesion-expirada');
  });

  it('borra la identidad si falla el perfil después de renovar', async () => {
    const restore = firstValueFrom(auth.restore());
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    http.expectOne('/api/auth/refresh').flush(grant());
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    http.expectOne('/api/auth/me').flush({}, { status: 403, statusText: 'Forbidden' });
    expect(await restore).toBeNull();
    expect(auth.token()).toBeNull();
  });

  it('limpia el estado si falla una renovación', async () => {
    const restore = firstValueFrom(auth.restore());
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    http.expectOne('/api/auth/refresh').flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(await restore).toBeNull();
    expect(auth.profile()).toBeNull();
  });

  it('mantiene las credenciales en el origen, protege la cookie y aplica permisos', async () => {
    const result = firstValueFrom(auth.login('test', crypto.randomUUID(), false));
    const login = http.expectOne('/api/auth/login');
    expect(login.request.withCredentials).toBe(true);
    expect(login.request.headers.get('X-CMMC-CSRF')).toBe('1');
    expect(login.request.headers.has('Authorization')).toBe(false);
    const initial = grant();
    login.flush(initial);
    const me = http.expectOne('/api/auth/me');
    expect(me.request.headers.get('Authorization')).toBe('Bearer ' + initial.accessToken);
    me.flush(profile);
    expect(await result).toEqual(profile);
    expect(auth.mustChangePassword()).toBe(true);
    const policy = TestBed.inject(PermissionService);
    expect(policy.any(['Users.Read', 'Sessions.ReadOwn'])).toBe(true);
    expect(policy.allows('Users.Read')).toBe(false);
    expect(await firstValueFrom(auth.restore())).toEqual(profile);
    auth.clear();
    expect(auth.token()).toBeNull();
    expect(policy.allows('Sessions.ReadOwn')).toBe(false);
  });

  it('retiene solo el desafío hasta verificar el segundo factor', async () => {
    expect(await firstValueFrom(auth.verify('', false))).toBeNull();
    const login = firstValueFrom(auth.login('test', crypto.randomUUID(), false));
    const challenge = crypto.randomUUID();
    http.expectOne('/api/auth/login').flush({ challenge });
    expect(await login).toBeNull();
    expect(auth.token()).toBeNull();
    const verified = firstValueFrom(auth.verify('123456', false));
    const step = http.expectOne('/api/auth/2fa/verify');
    expect(step.request.body.challenge).toEqual(challenge);
    step.flush(grant());
    http.expectOne('/api/auth/me').flush(profile);
    expect(await verified).toEqual(profile);
    expect(auth.challenge()).toBeNull();
  });

  it('comparte una sola renovación y descarta la respuesta posterior a la revocación', async () => {
    const before = auth.refresh();
    expect(auth.refresh()).toBe(before);
    const result = firstValueFrom(before);
    await new Promise<void>((resolve) => setTimeout(resolve, 0));
    auth.clear();
    http.expectOne('/api/auth/refresh').flush(grant());
    expect(await result).toBeNull();
    expect(auth.token()).toBeNull();
  });
});

it('omite el uso de cookies y la renovación en una petición de SSR', async () => {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: PLATFORM_ID, useValue: 'server' },
    ],
  });
  const service = TestBed.inject(AuthService);
  expect(await firstValueFrom(service.restore())).toBeNull();
  expect(await firstValueFrom(service.refresh())).toBeNull();
  TestBed.inject(HttpTestingController).verify();
});

describe('Mensajes de autenticación', () => {
  it.each([
    [0, 'login', 'comunicar'],
    [502, 'login', 'comunicar'],
    [504, 'login', 'comunicar'],
    [401, 'login', 'contraseña'],
    [401, 'verify', 'código'],
    [401, 'change', 'expiró'],
    [429, 'login', 'intentos'],
    [500, 'login', 'inesperado'],
    [403, 'login', 'datos'],
  ] as const)('responde a %i en %s', (status, mode, expected) => {
    expect(signInFeedback(new HttpErrorResponse({ status }), mode)).toContain(expected);
  });

  it('evita exponer detalles técnicos', () => {
    expect(signInFeedback(new TimeoutError(), 'login')).toContain('comunicar');
    expect(signInFeedback(new Error(), 'login')).toContain('inesperado');
  });
});
