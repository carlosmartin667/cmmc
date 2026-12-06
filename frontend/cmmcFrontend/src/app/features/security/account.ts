import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService, PermissionService } from '../../core/security/auth.service';
import { Page, SecurityApi, Session, SessionService } from '../../core/security/security-api';
import { PageFeedback } from './page-feedback';

@Component({
  imports: [FormsModule, RouterLink, DatePipe],
  templateUrl: './account.html',
})
export class Account {
  protected readonly auth = inject(AuthService);
  protected readonly permission = inject(PermissionService);
  private readonly sessions = inject(SessionService);
  private readonly api = inject(SecurityApi);
  protected readonly section = inject(ActivatedRoute).snapshot.data['section'] as string;
  protected readonly feedback = new PageFeedback();
  protected readonly items = signal<Page<Session> | null>(null);
  protected readonly key = signal('');
  protected readonly codes = signal<readonly string[]>([]);
  protected password = '';
  protected code = '';
  protected organization = '';

  constructor() {
    if (this.section === 'sessions') this.loadSessions();
    if (this.section === 'settings') {
      this.feedback.run(this.api.get<{ name: string }>('/settings'), (value) => (this.organization = value.name));
    }
  }

  protected loadSessions(offset = 0): void {
    this.feedback.run(this.sessions.list({ offset }), (value) => this.items.set(value));
  }

  protected revoke(session: Session): void {
    this.feedback.run(this.sessions.revoke(session.id), () => {
      if (session.current) this.auth.expired();
      else this.loadSessions();
    });
  }

  protected startTotp(): void {
    this.feedback.run(this.auth.authPost<{ sharedKey: string }>('2fa/setup', { password: this.password }),
      ({ sharedKey }) => this.key.set(sharedKey));
  }

  protected factor(action: 'enable' | 'disable' | 'recovery-codes'): void {
    this.feedback.run(this.auth.authPost<{ codes: string[] } | null>('2fa/' + action, { password: this.password, code: this.code }),
      (response) => {
        this.codes.set(response?.codes ?? []);
        this.key.set('');
        this.password = '';
        this.code = '';
        this.auth.clear();
        this.feedback.notice.set('Se revocaron las sesiones. Volvé a ingresar cuando hayas guardado tus códigos.');
      });
  }

  protected resend(): void {
    this.feedback.run(this.auth.authPost('resend-confirmation', {}), () =>
      this.feedback.notice.set('Se solicitó el envío del correo de confirmación.'));
  }

  protected logout(all: boolean): void {
    this.feedback.run(this.auth.logout(all), () => undefined);
  }

  protected settings(): void {
    this.feedback.run(this.api.write('PUT', '/settings', { name: this.organization }), () =>
      this.feedback.notice.set('Configuración guardada.'));
  }
}
