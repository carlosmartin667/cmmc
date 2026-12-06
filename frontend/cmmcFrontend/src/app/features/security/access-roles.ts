import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PermissionService } from '../../core/security/auth.service';
import { AuditRow, Page, Role, RoleService, SecurityApi } from '../../core/security/security-api';
import { PageFeedback } from './page-feedback';

@Component({
  imports: [FormsModule, DatePipe],
  templateUrl: './access-roles.html',
})
export class AccessRoles {
  private readonly service = inject(RoleService);
  private readonly api = inject(SecurityApi);
  protected readonly permissions = inject(PermissionService);
  protected readonly feedback = new PageFeedback();
  protected readonly page = signal<Page<Role> | null>(null);
  protected readonly selected = signal<Role | null>(null);
  protected readonly creating = signal(false);
  protected readonly assigned = signal<readonly string[]>([]);
  protected readonly catalog = signal<readonly string[]>([]);
  protected readonly members = signal<readonly string[] | null>(null);
  protected readonly history = signal<readonly AuditRow[] | null>(null);
  protected readonly permissionGroups = computed(() => {
    const grouped = new Map<string, string[]>();
    for (const code of this.catalog()) {
      const module = code.split('.')[0];
      const entries = grouped.get(module) ?? [];
      entries.push(code);
      grouped.set(module, entries);
    }
    return [...grouped.entries()];
  });

  protected edit = { name: '', displayName: '', level: 6 };

  constructor() {
    this.load();
    this.api.get<string[]>('/permissions').subscribe({ next: (codes) => this.catalog.set(codes), error: () => this.catalog.set([]) });
  }

  protected load(offset = 0): void {
    this.feedback.run(this.service.list({ offset }), (value) => this.page.set(value));
  }

  protected open(role: Role | null): void {
    this.selected.set(role);
    this.creating.set(role === null);
    this.members.set(null);
    this.history.set(null);
    this.assigned.set([]);
    this.edit = role
      ? { name: role.code, displayName: role.displayName, level: role.level }
      : { name: '', displayName: '', level: 6 };
    if (role) this.feedback.run(this.api.get<string[]>('/roles/' + role.id + '/permissions'), (codes) => this.assigned.set(codes));
  }

  protected toggle(code: string, checked: boolean): void {
    this.assigned.update((values) => checked ? [...values, code] : values.filter((value) => value !== code));
  }

  protected save(): void {
    const role = this.selected();
    this.mutate(role ? 'PUT' : 'POST', role ? '/' + role.id : '', this.edit);
  }

  protected mutate(method: 'POST' | 'PUT' | 'PATCH', resource: string, body: object): void {
    this.feedback.run(this.api.write(method, '/roles' + resource, body), () => {
      this.selected.set(null);
      this.creating.set(false);
      this.load(this.page()?.offset ?? 0);
    });
  }

  protected listMembers(role: Role): void {
    this.feedback.run(this.api.get<string[]>('/roles/' + role.id + '/members'), (members) => this.members.set(members));
  }

  protected listHistory(role: Role): void {
    this.feedback.run(this.api.get<Page<AuditRow>>('/roles/' + role.id + '/history'),
      (page) => this.history.set(page.items));
  }
}
