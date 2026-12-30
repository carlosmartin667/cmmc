import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/security/auth.service';
import { Role, Session, User } from '../../core/security/security-api';
import { AccessRoles } from './access-roles';
import { Directory } from './directory';
import { Hierarchy } from './hierarchy';
import { Account } from './account';
import { Activity } from './activity';

const user: User = {
  id: 'u',
  userName: 'demo',
  firstName: 'Luz',
  lastName: 'Paz',
  email: 'test@example.test',
  managerUserId: null,
  roles: ['READ'],
  active: true,
  lastLoginAtUtc: null,
  level: 4,
};
const role: Role = {
  id: 'r',
  code: 'READ',
  displayName: 'Lectura',
  level: 4,
  system: false,
  active: true,
};
const session: Session = {
  id: 's',
  userId: 'u',
  created: '',
  lastSeen: '',
  expires: '',
  remembered: false,
  current: false,
};
const data = { section: '', own: false };
const page = { items: [user], offset: 20, total: 21, limit: 20 };
let http: HttpTestingController;

beforeEach(() => {
  data.section = '';
  data.own = false;
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: ActivatedRoute, useValue: { snapshot: { data } } },
    ],
  });
  http = TestBed.inject(HttpTestingController);
  vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  vi.spyOn(TestBed.inject(AuthService), 'profile').mockReturnValue({
    ...user,
    roles: ['ADMIN'],
    permissions: ['Roles.Read', 'Roles.AssignPermissions'],
    mustChangePassword: false,
    twoFactorEnabled: false,
  });
});
afterEach(() => {
  http.verify();
  vi.restoreAllMocks();
  vi.useRealTimers();
});

function request(path: string, method = 'GET') {
  return http.expectOne((r) => r.method === method && r.url === '/api/' + path);
}
function forbidden(path: string) {
  request(path).flush(null, { status: 403, statusText: 'Forbidden' });
}

it('asocia solo los roles del usuario y mantiene la página al editar', () => {
  const view = TestBed.createComponent(Directory).componentInstance;
  const list = request('users');
  expect(list.request.params.has('active')).toBe(false);
  list.flush(page);
  request('roles').flush({ items: [role] });
  request('permissions').flush(['Users.Read']);
  view['open'](user);
  request('users/u/permissions').flush(['Users.Read']);
  expect(view['selectedRoles']()).toEqual(['r']);
  view['toggleRole']('r', false);
  expect(view['selectedRoles']()).toEqual([]);
  view['toggleRole']('r', true);
  view['save']();
  const update = request('users/u', 'PUT');
  expect(update.request.body).toEqual({
    firstName: user.firstName,
    lastName: user.lastName,
    email: user.email,
  });
  update.flush(null);
  const reload = request('users');
  expect(reload.request.params.get('offset')).toBe('20');
  reload.flush(page);
  view['open'](null);
  expect(view['edit'].managerUserId).toBe('u');
  view['save']();
  request('users', 'POST').flush({ id: 'v' });
  request('users').flush(page);
  expect(view['creating']()).toBe(false);
});

it('mantiene independientes los permisos, las sesiones y la actividad de un usuario', () => {
  const view = TestBed.createComponent(Directory).componentInstance;
  request('users').flush(page);
  forbidden('permissions');
  forbidden('roles');
  view['sessionsFor'](user);
  request('users/u/sessions').flush({ items: [session] });
  expect(view['userSessions']()).toEqual([session]);
  view['revoke'](user, session);
  request('sessions/s', 'DELETE').flush(null);
  request('users/u/sessions').flush({ items: [] });
  expect(view['userSessions']()).toEqual([]);
  view['activity'](user);
  const audit = request('audit');
  expect(audit.request.params.get('userId')).toBe('u');
  audit.flush({ items: [{ id: 5 }] });
  expect(view['userActivity']()).toEqual([{ id: 5 }]);
  view['open'](null);
  expect(view['userActivity']()).toBeNull();
});

it('agrupa permisos por módulo y restablece el rol después de editar', () => {
  const view = TestBed.createComponent(AccessRoles).componentInstance;
  request('roles').flush({ items: [role], offset: 0 });
  request('permissions').flush(['Users.Read', 'Users.Edit', 'Roles.Read']);
  expect(view['permissionGroups']()).toEqual([
    ['Users', ['Users.Read', 'Users.Edit']],
    ['Roles', ['Roles.Read']],
  ]);
  view['open'](role);
  request('roles/r/permissions').flush(['Users.Read']);
  view['toggle']('Users.Edit', true);
  view['toggle']('Users.Read', false);
  expect(view['assigned']()).toEqual(['Users.Edit']);
  view['listMembers'](role);
  request('roles/r/members').flush(['u']);
  view['listHistory'](role);
  request('roles/r/history').flush({ items: [{ id: 1 }] });
  expect(view['history']()).toEqual([{ id: 1 }]);
  view['save']();
  request('roles/r', 'PUT').flush(null);
  request('roles').flush({ items: [] });
  view['open'](null);
  expect(view['members']()).toBeNull();
  view['save']();
  request('roles', 'POST').flush({ id: 'r2' });
  request('roles').flush({ items: [] });
  expect(view['creating']()).toBe(false);
});

it('gestiona las respuestas denegadas y los errores de red sin revelar el servidor', () => {
  const view = TestBed.createComponent(AccessRoles).componentInstance;
  forbidden('roles');
  forbidden('permissions');
  expect(view['feedback'].error()).toContain('permiso');
  expect(view['permissionGroups']()).toEqual([]);
  view['load']();
  request('roles').error(new ProgressEvent('error'));
  expect(view['feedback'].busy()).toBe(false);
  expect(view['feedback'].error()).toContain('servicio');
});

it('agrupa subordinados solo bajo su responsable y admite una jerarquía vacía', () => {
  const fixture = TestBed.createComponent(Hierarchy);
  const view = fixture.componentInstance;
  const subordinate = { id: 'a', managerUserId: 'u' };
  request('users/hierarchy').flush({
    managers: [{ id: 'mgr', displayName: 'Titular' }],
    subordinates: [
      { ...user, displayName: 'Principal' },
      { ...subordinate, displayName: 'Delegado' },
      { ...subordinate, id: 'b' },
    ],
  });
  fixture.detectChanges();
  expect(fixture.nativeElement.textContent).toContain('Delegado');
  expect(
    view['children']()
      .get('u')
      ?.map((x) => x.id),
  ).toEqual(['a', 'b']);
  const empty = TestBed.createComponent(Hierarchy).componentInstance;
  request('users/hierarchy').flush({ managers: [], subordinates: [] });
  expect(empty['root']()).toBeNull();
});

it('restablece el formulario al crear sin resultados ni superior del perfil', () => {
  const view = TestBed.createComponent(Directory).componentInstance;
  request('users').flush(null, { status: 500, statusText: 'Unavailable' });
  request('roles').flush({ items: [role] });
  request('permissions').flush([]);
  vi.mocked(TestBed.inject(AuthService).profile).mockReturnValue(null);
  view['open'](null);
  view['save']();
  const create = request('users', 'POST');
  expect(create.request.body.managerUserId).toBe('');
  create.flush({ id: 'v' });
  const reload = request('users');
  expect(reload.request.params.get('offset')).toBe('0');
  reload.flush(page);
});

it('evita consultar roles y permisos cuando la cuenta no puede administrarlos', () => {
  vi.mocked(TestBed.inject(AuthService).profile).mockReturnValue(null);
  const view = TestBed.createComponent(Directory).componentInstance;
  request('users').flush({ items: [] });
  view['open'](null);
  expect(view['edit'].managerUserId).toBe('');
  view['open']({ ...user, managerUserId: 'm' });
  expect(view['edit'].managerUserId).toBe('m');
  expect(view['selectedRoles']()).toEqual([]);
});

it('distingue revocar otra sesión de revocar la sesión actual', () => {
  data.section = 'sessions';
  const view = TestBed.createComponent(Account).componentInstance;
  request('sessions').flush({ items: [session] });
  view['revoke'](session);
  request('sessions/s', 'DELETE').flush(null);
  request('sessions').flush({ items: [] });
  expect(view['items']()?.items).toEqual([]);
  view['revoke']({ ...session, current: true });
  request('sessions/s', 'DELETE').flush(null);
  expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/sesion-expirada');
});

it('borra los datos de alta de TOTP y muestra los códigos una vez', () => {
  const view = TestBed.createComponent(Account).componentInstance;
  view['password'] = crypto.randomUUID();
  view['startTotp']();
  request('auth/2fa/setup', 'POST').flush({ sharedKey: 'fixture' });
  expect(view['key']()).toEqual('fixture');
  view['factor']('enable');
  request('auth/2fa/enable', 'POST').flush({ codes: ['sample'] });
  expect(view['password']).toBe('');
  expect(view['key']()).toBe('');
  expect(view['codes']()).toEqual(['sample']);
  view['factor']('disable');
  request('auth/2fa/disable', 'POST').flush(null);
  expect(view['codes']()).toEqual([]);
  view['logout'](true);
  request('auth/logout-all', 'POST').flush(null);
  expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/ingresar');
});

it('guarda el nombre de la organización', () => {
  data.section = 'settings';
  const view = TestBed.createComponent(Account).componentInstance;
  request('settings').flush({ name: 'Desarrollo' });
  expect(view['organization']).toBe('Desarrollo');
  view['settings']();
  request('settings', 'PUT').flush(null);
  expect(view['feedback'].notice()).toContain('guardada');
});

it('limita las consultas propias y restablece el detalle de auditoría al paginar', () => {
  data.own = true;
  const view = TestBed.createComponent(Activity).componentInstance;
  request('audit/me').flush(page);
  view['detail'](7);
  request('audit/7').flush({ id: 7 });
  expect(view['selected']()?.id).toBe(7);
  view['load'](20);
  request('audit/me').flush(page);
  expect(view['selected']()).toBeNull();
});

it('filtra por fechas UTC, exporta y libera el enlace de descarga', () => {
  const view = TestBed.createComponent(Activity).componentInstance;
  request('audit').flush(page);
  forbidden('audit/statistics');
  view['filters'].from = '2026-12-01T12:00';
  view['filters'].to = '2026-12-02T12:00';
  view['load']();
  request('audit').flush(page);
  request('audit/statistics').flush([{ result: 'OK', count: 3 }]);
  expect(view['counts']()[0]?.count).toBe(3);
  vi.useFakeTimers();
  const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
  const revoke = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);
  vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:fixture');
  view['export']();
  const download = request('audit/export');
  expect(download.request.params.get('from')).toBe(new Date(view['filters'].from).toISOString());
  download.flush(new Blob(['[]']));
  expect(click).toHaveBeenCalledOnce();
  vi.advanceTimersByTime(1000);
  expect(revoke).toHaveBeenCalledWith('blob:fixture');
});
