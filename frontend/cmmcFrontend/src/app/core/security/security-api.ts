import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';

export interface Page<T> {
  readonly items: readonly T[];
  readonly total: number;
  readonly offset: number;
  readonly limit: number;
}

export interface User {
  readonly id: string;
  readonly userName: string;
  readonly email: string;
  readonly firstName: string;
  readonly lastName: string;
  readonly managerUserId: string | null;
  readonly active: boolean;
  readonly lastLoginAtUtc: string | null;
  readonly level: number;
  readonly roles: readonly string[];
}

export interface Role {
  readonly id: string;
  readonly code: string;
  readonly displayName: string;
  readonly level: number;
  readonly active: boolean;
  readonly system: boolean;
}

export interface Session {
  readonly id: string;
  readonly userId: string;
  readonly created: string;
  readonly lastSeen: string;
  readonly expires: string;
  readonly remembered: boolean;
  readonly current: boolean;
}

export interface HierarchyNode {
  readonly id: string;
  readonly displayName: string;
  readonly managerUserId: string | null;
  readonly level: number;
}

export interface AuditRow {
  readonly id: number;
  readonly actorUserId: string | null;
  readonly actorUserName: string | null;
  readonly actorRoles: string;
  readonly actorHierarchyLevel: number | null;
  readonly module: string;
  readonly action: string;
  readonly createdAtUtc: string;
  readonly result: string;
  readonly correlationId: string;
  readonly statusCode: number;
  readonly previousValues: string | null;
  readonly newValues: string | null;
}

export type Query = Record<string, string | number | boolean | null | undefined>;

@Injectable({ providedIn: 'root' })
export class SecurityApi {
  private readonly http = inject(HttpClient);

  get<T>(path: string, query: Query = {}) {
    return this.http.get<T>(environment.apiBaseUrl + path, {
      params: this.parameters(query),
      transferCache: false,
    });
  }

  write<T>(method: 'POST' | 'PUT' | 'PATCH' | 'DELETE', path: string, body?: object) {
    return this.http.request<T>(method, environment.apiBaseUrl + path, { body, transferCache: false });
  }

  file(path: string, query: Query) {
    return this.http.get(environment.apiBaseUrl + path, {
      params: this.parameters(query), responseType: 'blob', transferCache: false,
    });
  }

  private parameters(query: Query) {
    return new HttpParams({
      fromObject: Object.fromEntries(
        Object.entries(query).flatMap(([key, value]) => value === '' || value == null ? [] : [[key, value]]),
      ),
    });
  }
}

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly api = inject(SecurityApi);
  list(query: Query) { return this.api.get<Page<User>>('/users', query); }
}

@Injectable({ providedIn: 'root' })
export class RoleService {
  private readonly api = inject(SecurityApi);
  list(query: Query) { return this.api.get<Page<Role>>('/roles', query); }
}

@Injectable({ providedIn: 'root' })
export class HierarchyService {
  private readonly api = inject(SecurityApi);
  read() {
    return this.api.get<{ managers: HierarchyNode[]; subordinates: HierarchyNode[] }>('/users/hierarchy');
  }
}

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly api = inject(SecurityApi);
  list(query: Query, user?: string) {
    return this.api.get<Page<Session>>(user ? '/users/' + user + '/sessions' : '/sessions', query);
  }
  revoke(id: string) { return this.api.write<void>('DELETE', '/sessions/' + id); }
}

@Injectable({ providedIn: 'root' })
export class AuditService {
  private readonly api = inject(SecurityApi);
  list(query: Query, own: boolean) { return this.api.get<Page<AuditRow>>(own ? '/audit/me' : '/audit', query); }
  detail(id: number) { return this.api.get<AuditRow>('/audit/' + id); }
  statistics(query: Query) { return this.api.get<{ result: string; count: number }[]>('/audit/statistics', query); }
  export(query: Query) { return this.api.file('/audit/export', query); }
}
