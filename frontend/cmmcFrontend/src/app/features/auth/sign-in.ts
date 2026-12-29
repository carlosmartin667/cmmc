import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/security/auth.service';
import { Observable } from 'rxjs';
import { Icon } from '../../shared/icon';
import { signInFeedback } from './sign-in-feedback';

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
    login: 'Ingresar a CMMC', verify: 'Verificar segundo factor', invalid: 'Acceso denegado',
    expired: 'Sesión expirada', change: 'Cambiar contraseña',
  })[this.mode] ?? 'CMMC');
  protected readonly feedback = signal('');
  protected readonly busy = signal(false);
  protected login = '';
  protected password = '';
  protected currentPassword = '';
  protected code = '';
  protected remember = false;
  protected recovery = false;

  protected submit(): void {
    if (this.mode === 'login') {
      this.run(() => this.auth.login(this.login, this.password, this.remember), () => {
        this.password = '';
        void this.router.navigateByUrl(this.auth.challenge() ? '/verificar' : this.nextPage());
      });
    } else if (this.mode === 'verify') {
      if (!this.auth.challenge()) {
        void this.router.navigateByUrl('/ingresar');
        return;
      }
      this.run(() => this.auth.verify(this.code, this.recovery), () => void this.router.navigateByUrl(this.nextPage()));
    } else if (this.mode === 'change') {
      this.run(() => this.auth.authPost('change-password', { currentPassword: this.currentPassword, password: this.password }), () => {
        this.auth.clear();
        void this.router.navigateByUrl('/ingresar');
      });
    }
  }

  protected logout(): void {
    this.run(() => this.auth.logout());
  }

  private nextPage(): string {
    return this.auth.mustChangePassword() ? '/cambiar-clave' : '/';
  }

  private run<T>(operation: () => Observable<T>, success?: () => void): void {
    if (this.busy()) return;
    this.feedback.set('');
    this.busy.set(true);
    operation().subscribe({
      next: () => { this.busy.set(false); success?.(); },
      error: (cause: unknown) => {
        this.busy.set(false);
        this.feedback.set(signInFeedback(cause, this.mode));
      },
    });
  }
}
