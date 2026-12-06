import { Routes } from '@angular/router';
import { authGuard, permissionGuard } from './core/security/security.guards';
import { MainLayout } from './layouts/main-layout/main-layout';

const signIn = () => import('./features/auth/sign-in').then((page) => page.SignIn);
const account = () => import('./features/security/account').then((page) => page.Account);
const activity = () => import('./features/security/activity').then((page) => page.Activity);
const roles = () => import('./features/security/access-roles').then((page) => page.AccessRoles);

export const routes: Routes = [
  { path: 'ingresar', title: 'Ingresar | CMMC', data: { mode: 'login' }, loadComponent: signIn },
  { path: 'verificar', title: 'Segundo factor | CMMC', data: { mode: 'verify' }, loadComponent: signIn },
  { path: 'recuperar', title: 'Recuperar contraseña | CMMC', data: { mode: 'forgot' }, loadComponent: signIn },
  { path: 'restablecer', title: 'Restablecer contraseña | CMMC', data: { mode: 'reset' }, loadComponent: signIn },
  { path: 'confirmar-correo', title: 'Confirmar correo | CMMC', data: { mode: 'confirm' }, loadComponent: signIn },
  { path: 'acceso-denegado', title: 'Acceso denegado | CMMC', data: { mode: 'invalid' }, loadComponent: signIn },
  { path: 'sesion-expirada', title: 'Sesión expirada | CMMC', data: { mode: 'expired' }, loadComponent: signIn },
  { path: 'cambiar-clave', title: 'Cambiar contraseña | CMMC', data: { mode: 'change' }, canActivate: [authGuard], loadComponent: signIn },
  {
    path: '',
    component: MainLayout,
    canActivateChild: [authGuard],
    children: [
      {
        path: '', pathMatch: 'full', title: 'Panel de control | CMMC', data: { label: 'Panel de control' },
        loadComponent: () => import('./features/dashboard/dashboard').then((page) => page.Dashboard),
      },
      {
        path: 'estado', title: 'Estado del sistema | CMMC',
        data: { label: 'Estado del sistema', permissions: ['SystemStatus.Read'] }, canActivate: [permissionGuard],
        loadComponent: () => import('./features/system-status/system-status').then((page) => page.SystemStatus),
      },
      { path: 'perfil', title: 'Mi perfil | CMMC', data: { label: 'Mi perfil', section: 'profile' }, loadComponent: account },
      { path: 'seguridad', title: 'Mi seguridad | CMMC', data: { label: 'Mi seguridad', section: 'security' }, loadComponent: account },
      {
        path: 'sesiones', title: 'Mis sesiones | CMMC', data: { label: 'Mis sesiones', section: 'sessions', permissions: ['Sessions.ReadOwn'] },
        canActivate: [permissionGuard], loadComponent: account,
      },
      {
        path: 'actividad', title: 'Mi actividad | CMMC', data: { label: 'Mi actividad', own: true, permissions: ['Audit.ReadOwn'] },
        canActivate: [permissionGuard], loadComponent: activity,
      },
      {
        path: 'usuarios', title: 'Usuarios | CMMC', data: { label: 'Usuarios', permissions: ['Users.Read'] }, canActivate: [permissionGuard],
        loadComponent: () => import('./features/security/directory').then((page) => page.Directory),
      },
      {
        path: 'roles', title: 'Roles y permisos | CMMC', data: { label: 'Roles y permisos', permissions: ['Roles.Read'] },
        canActivate: [permissionGuard], loadComponent: roles,
      },
      {
        path: 'jerarquia', title: 'Jerarquía | CMMC', data: { label: 'Jerarquía', permissions: ['Users.Read'] }, canActivate: [permissionGuard],
        loadComponent: () => import('./features/security/hierarchy').then((page) => page.Hierarchy),
      },
      {
        path: 'auditoria', title: 'Auditoría | CMMC', data: { label: 'Auditoría', permissions: ['Audit.ReadHierarchy', 'Audit.ReadAll'] },
        canActivate: [permissionGuard], loadComponent: activity,
      },
      {
        path: 'configuracion', title: 'Configuración | CMMC', data: { label: 'Configuración', section: 'settings', permissions: ['Settings.Read'] },
        canActivate: [permissionGuard], loadComponent: account,
      },
    ],
  },
  {
    path: '**', title: 'Página no encontrada | CMMC',
    loadComponent: () => import('./shared/not-found').then((page) => page.NotFound),
  },
];
