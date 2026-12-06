import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../core/security/auth.service';
import { Observable } from 'rxjs';
import { Icon } from '../../shared/icon';

@Component({
  imports: [FormsModule, RouterLink, Icon],
  templateUrl: './sign-in.html',
  styleUrl: './sign-in.scss',
})
export class SignIn {
  protected readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  protected readonly mode = this.route.snapshot.data['mode'] as string;
  protected readonly title = computed(() => ({
    login: 'Ingresar a CMMC', verify: 'Verificar segundo factor', forgot: 'Recuperar contraseña',
    reset: 'Restablecer contraseña', confirm: 'Confirmar correo', invalid: 'Acceso denegado',
    expired: 'Sesión expirada', change: 'Cambiar contraseña',
  })[this.mode] ?? 'CMMC');
  protected readonly feedback = signal('');
  protected readonly error = signal(false);
  protected readonly busy = signal(false);
  protected login = '';
  protected password = '';
  protected currentPassword = '';
  protected code = '';
  protected email = '';
  protected remember = false;
  protected recovery = false;

  protected submit(): void {
    this.error.set(false);
    this.feedback.set('');
    if (this.mode === 'login') {
      this.run(this.auth.login(this.login, this.password, this.remember), () => {
        this.password = '';
        void this.router.navigateByUrl(this.auth.challenge() ? '/verificar' : this.nextPage());
      });
    } else if (this.mode === 'verify') {
      if (!this.auth.challenge()) {
        void this.router.navigateByUrl('/ingresar');
        return;
      }
      this.run(this.auth.verify(this.code, this.recovery), () => void this.router.navigateByUrl(this.nextPage()));
    } else {
      this.accountOperation();
    }
  }

  private accountOperation(): void {
    const values = new URLSearchParams(this.route.snapshot.fragment ?? '');
    const token = values.get('token') ?? '';
    const userId = values.get('userId') ?? '';
    if (this.mode === 'forgot') {
      this.run(this.auth.authPost('forgot-password', { email: this.email }), () =>
        this.feedback.set('Si la cuenta puede recibir correo, se enviarán las instrucciones.'));
    } else if (this.mode === 'reset' || this.mode === 'confirm') {
      if (!token || !userId) {
        this.error.set(true);
        this.feedback.set('El enlace de la operación está incompleto.');
        return;
      }
      const request = this.mode === 'reset'
        ? this.auth.authPost('reset-password', { userId, token, password: this.password })
        : this.auth.authPost('confirm-email', { userId, token });
      this.run(request, () => void this.router.navigateByUrl('/ingresar', { replaceUrl: true }));
    } else if (this.mode === 'change') {
      this.run(this.auth.authPost('change-password', { currentPassword: this.currentPassword, password: this.password }), () => {
        this.auth.clear();
        void this.router.navigateByUrl('/ingresar');
      });
    }
  }

  private nextPage(): string {
    return this.auth.mustChangePassword() ? '/cambiar-clave' : '/';
  }

  private run<T>(operation: Observable<T>, success: () => void): void {
    this.busy.set(true);
    operation.subscribe({
      next: () => { this.busy.set(false); success(); },
      error: (cause: unknown) => {
        this.busy.set(false);
        this.error.set(true);
        const limited = cause instanceof HttpErrorResponse && cause.status === 429;
        this.feedback.set(limited ? 'Demasiados intentos. Volvé a probar en un minuto.' : 'No se pudo completar la operación. Revisá los datos ingresados.');
      },
    });
  }
}
