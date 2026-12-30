import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { of, Subject, throwError, TimeoutError } from 'rxjs';
import { expect, it, vi } from 'vitest';
import { AuthService } from '../../core/security/auth.service';
import { SignIn } from './sign-in';

class Form extends SignIn {
  send() {
    this.submit();
  }
  close() {
    this.logout();
  }
  status() {
    return { busy: this.busy(), title: this.title(), message: this.feedback() };
  }
}

function setup(mode: string, challenge = false, forced = false) {
  const router = { navigateByUrl: vi.fn() };
  const auth = {
    login: vi.fn(() => of(null)),
    authPost: vi.fn(() => of(null)),
    logout: vi.fn(() => of(null)),
    verify: vi.fn(() => of(null)),
    challenge: () => challenge,
    mustChangePassword: () => forced,
    clear: vi.fn(),
  };
  TestBed.configureTestingModule({
    providers: [
      { provide: ActivatedRoute, useValue: { snapshot: { data: { mode } } } },
      { provide: Router, useValue: router },
      { provide: AuthService, useValue: auth },
    ],
  });
  return { form: TestBed.runInInjectionContext(() => new Form()), auth, router };
}

it.each([
  ['login', false, false, '/'],
  ['login', true, false, '/verificar'],
  ['verify', true, true, '/cambiar-clave'],
  ['verify', false, false, '/ingresar'],
  ['change', false, false, '/ingresar'],
  ['login', false, true, '/cambiar-clave'],
  ['verify', true, false, '/'],
] as const)('gestiona %s hacia %s con la ruta esperada', (mode, challenge, forced, path) => {
  const { form, auth, router } = setup(mode, challenge, forced);
  expect(form.status().title).toBeTruthy();
  form.send();
  expect(router.navigateByUrl).toHaveBeenCalledWith(path);
  if (mode === 'change') expect(auth.clear).toHaveBeenCalledOnce();
  if (mode === 'verify' && !challenge) expect(auth.verify).not.toHaveBeenCalled();
  form.close();
  expect(auth.logout).toHaveBeenCalledOnce();
});

it.each(['expired', 'invalid', 'unknown'])(
  'muestra un título para %s y permite cerrar sesión',
  (mode) => {
    const { form, auth } = setup(mode);
    expect(form.status().title).toBeTruthy();
    form.send();
    expect(auth.login).not.toHaveBeenCalled();
    form.close();
    expect(auth.logout).toHaveBeenCalledOnce();
  },
);

it('recupera el formulario tras un error y descarta envíos concurrentes', () => {
  const { form, auth, router } = setup('login');
  auth.login.mockReturnValueOnce(throwError(() => new TimeoutError()));
  form.send();
  expect(form.status().message).toContain('comunicar');
  const pending = new Subject<null>();
  auth.login.mockReturnValueOnce(pending);
  form.send();
  form.send();
  expect(auth.login).toHaveBeenCalledTimes(2);
  expect(form.status().busy).toBe(true);
  pending.error(new HttpErrorResponse({ status: 401 }));
  expect(form.status().busy).toBe(false);
  expect(router.navigateByUrl).not.toHaveBeenCalled();
});
