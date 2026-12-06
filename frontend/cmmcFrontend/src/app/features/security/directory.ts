import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService, PermissionService } from '../../core/security/auth.service';
import { AuditService, AuditRow, Page, Role, SecurityApi, Session, SessionService, User, UserService } from '../../core/security/security-api';
import { PageFeedback } from './page-feedback';

const emptyUser = { userName: '', email: '', firstName: '', lastName: '', managerUserId: '', password: '' };

@Component({
  imports: [FormsModule, DatePipe],
  templateUrl: './directory.html',
})
export class Directory {
  private readonly users = inject(UserService);
  private readonly api = inject(SecurityApi);
  private readonly sessions = inject(SessionService);
  private readonly audit = inject(AuditService);
  protected readonly auth = inject(AuthService);
  protected readonly permissions = inject(PermissionService);
  protected readonly feedback = new PageFeedback();
  protected readonly page = signal<Page<User> | null>(null);
  protected readonly roles = signal<readonly Role[]>([]);
  protected readonly selected = signal<User | null>(null);
  protected readonly creating = signal(false);
  protected readonly selectedRoles = signal<readonly string[]>([]);
  protected readonly userPermissions = signal<readonly string[]>([]);
  protected readonly catalog = signal<readonly string[]>([]);
  protected readonly userSessions = signal<readonly Session[] | null>(null);
  protected readonly userActivity = signal<readonly AuditRow[] | null>(null);
  protected edit = { ...emptyUser };
  protected search = '';
  protected status = '';
  protected permission = '';
  protected grant = true;

  constructor() {
    this.load();
    if (this.permissions.allows('Roles.Read')) {
      this.api.get<Page<Role>>('/roles', { limit: 100 }).subscribe({ next: (page) => this.roles.set(page.items), error: () => this.roles.set([]) });
    }
    if (this.permissions.allows('Roles.AssignPermissions')) {
      this.api.get<string[]>('/permissions').subscribe({ next: (codes) => this.catalog.set(codes), error: () => this.catalog.set([]) });
    }
  }

  protected load(offset = 0): void {
    this.feedback.run(this.users.list({ search: this.search, offset, active: this.status || null }), (result) => this.page.set(result));
  }

  protected open(user: User | null): void {
    this.selected.set(user);
    this.creating.set(user === null);
    this.userSessions.set(null);
    this.userActivity.set(null);
    this.edit = user
      ? { ...emptyUser, firstName: user.firstName, lastName: user.lastName, email: user.email, managerUserId: user.managerUserId ?? '' }
      : { ...emptyUser, managerUserId: this.auth.profile()?.id ?? '' };
    this.selectedRoles.set(this.roles().filter((role) => user?.roles.includes(role.code)).map((role) => role.id));
    this.userPermissions.set([]);
    if (user && this.permissions.allows('Roles.AssignPermissions')) {
      this.feedback.run(this.api.get<string[]>('/users/' + user.id + '/permissions'), (codes) => this.userPermissions.set(codes));
    }
  }

  protected toggleRole(id: string, checked: boolean): void {
    this.selectedRoles.update((ids) => checked ? [...ids, id] : ids.filter((item) => item !== id));
  }

  protected save(): void {
    const user = this.selected();
    if (user) {
      this.mutate('PUT', '/' + user.id, { firstName: this.edit.firstName, lastName: this.edit.lastName, email: this.edit.email });
    } else {
      this.mutate('POST', '', this.edit);
    }
  }

  protected mutate(method: 'POST' | 'PATCH' | 'PUT', route: string, body: object): void {
    this.feedback.run(this.api.write(method, '/users' + route, body), () => {
      this.edit.password = '';
      this.creating.set(false);
      this.selected.set(null);
      this.load(this.page()?.offset ?? 0);
    });
  }

  protected sessionsFor(user: User): void {
    this.feedback.run(this.sessions.list({ limit: 100 }, user.id), (result) => this.userSessions.set(result.items));
  }

  protected revoke(user: User, session: Session): void {
    this.feedback.run(this.sessions.revoke(session.id), () => this.sessionsFor(user));
  }

  protected activity(user: User): void {
    this.feedback.run(this.audit.list({ userId: user.id }, false), (result) => this.userActivity.set(result.items));
  }
}
