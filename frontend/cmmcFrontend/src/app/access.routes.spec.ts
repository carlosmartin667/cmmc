import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { routes } from './app.routes';
import { appConfig } from './app.config';
import { environment } from '../environments/environment.development';
import { ApiFailure } from './core/interceptors/api-errors';
import { SystemApi } from './core/services/system-api';
import { throwError } from 'rxjs';
import { serverRoutes } from './app.routes.server';
import { apiErrors } from './core/interceptors/api-errors';
import { AuthService, Profile } from './core/security/auth.service';
import { Appearance } from './core/services/appearance';
import { SystemMonitor } from './core/services/system-monitor';
import { MainLayout } from './layouts/main-layout/main-layout';
import { PreferencesDialog } from './shared/preferences-dialog';
import { By } from '@angular/platform-browser';
import { DOCUMENT } from '@angular/common';

const profile: Profile = {
  id: '1',
  userName: 'demo',
  firstName: 'Luz',
  lastName: 'Test',
  email: 'test@example.test',
  roles: ['ADMIN'],
  permissions: ['Audit.ReadAll', 'SystemStatus.Read', 'Users.Read'],
  mustChangePassword: false,
  twoFactorEnabled: false,
};
let http: HttpTestingController;
let auth: AuthService;
let router: Router;

beforeEach(() => {
  TestBed.configureTestingModule({
    providers: [
      provideRouter(routes),
      provideHttpClient(withInterceptors([apiErrors])),
      provideHttpClientTesting(),
    ],
  });
  auth = TestBed.inject(AuthService);
  router = TestBed.inject(Router);
  http = TestBed.inject(HttpTestingController);
});
afterEach(() => {
  http.verify();
  vi.useRealTimers();
  vi.restoreAllMocks();
});

it.each([
  ['/', null, '/ingresar'],
  ['/roles', null, '/ingresar'],
  ['/usuarios', null, '/ingresar'],
  ['/acceso-denegado', null, '/acceso-denegado'],
  ['/', { ...profile, mustChangePassword: true }, '/cambiar-clave'],
  ['/usuarios', { ...profile, mustChangePassword: true }, '/cambiar-clave'],
  ['/roles', profile, '/acceso-denegado'],
  ['/perfil', profile, '/perfil'],
  ['/perfil', { ...profile, permissions: [] }, '/perfil'],
  ['/auditoria', profile, '/auditoria'],
  ['/verificar', null, '/verificar'],
  ['/sesion-expirada', null, '/sesion-expirada'],
  ['/ruta-inexistente', null, '/ruta-inexistente'],
] as const)(
  'aplica las restricciones de navegación de %s hacia %s',
  async (path, identity, expected) => {
    vi.spyOn(auth, 'restore').mockReturnValue(of(identity));
    vi.spyOn(auth, 'profile').mockReturnValue(identity);
    const harness = await RouterTestingHarness.create(path);
    if (path === '/auditoria') {
      http.expectOne((r) => r.url === '/api/audit').flush({ items: [] });
      http.expectOne((r) => r.url === '/api/audit/statistics').flush([]);
      harness.detectChanges();
    }
    expect(router.url).toBe(expected);
    expect(harness.routeNativeElement?.textContent?.trim()).toBeTruthy();
  },
);

it('las rutas de sesión se renderizan en el cliente y cargan su página', async () => {
  expect(appConfig.providers.length).toBeGreaterThan(0);
  expect(environment.apiBaseUrl).toBe('/api');
  expect(new URL(environment.swaggerUrl).protocol).toBe('https:');
  const workspace = routes.find((r) => r.children);
  const pages = [...routes, ...(workspace?.children ?? [])];
  for (const route of pages) {
    if (!route.loadComponent) continue;
    const component = await TestBed.runInInjectionContext(() => route.loadComponent?.());
    expect(component).toBeTypeOf('function');
    expect(serverRoutes.some((rule) => rule.path === route.path)).toBe(true);
  }
});

it('restaura la preferencia visual y sigue el sistema aunque se deniegue el almacenamiento', async () => {
  const browser = TestBed.inject(DOCUMENT).defaultView!;
  const read = vi.fn((key: string) => (key === 'cmmc.theme' ? 'light' : 'collapsed'));
  const storage = Object.getOwnPropertyDescriptor(browser, 'localStorage')!;
  const media = Object.getOwnPropertyDescriptor(browser, 'matchMedia');
  Object.defineProperty(browser, 'localStorage', {
    configurable: true,
    value: { getItem: read, setItem: vi.fn() },
  });
  const preferences = TestBed.inject(Appearance);
  const scheme = Object.assign(new EventTarget(), { matches: false });
  Object.defineProperty(browser, 'matchMedia', { configurable: true, value: () => scheme });
  try {
    vi.spyOn(auth, 'restore').mockReturnValue(of(profile));
    vi.spyOn(auth, 'profile').mockReturnValue(profile);
    const harness = await RouterTestingHarness.create('/perfil');
    harness.detectChanges();
    await harness.fixture.whenStable();
    TestBed.tick();
    expect(read).toHaveBeenCalledWith('cmmc.theme');
    expect(preferences.theme()).toBe('light');
    expect(preferences.collapsed()).toBe(true);
    preferences.theme.set('system');
    scheme.dispatchEvent(Object.assign(new Event('change'), { matches: true }));
    expect(preferences.dark()).toBe(true);
    vi.spyOn(browser.localStorage, 'setItem').mockImplementation(() => {
      throw new Error('Sin acceso');
    });
    TestBed.tick();
    expect(preferences.dark()).toBe(true);
  } finally {
    Object.defineProperty(browser, 'localStorage', storage);
    if (media) Object.defineProperty(browser, 'matchMedia', media);
    else Reflect.deleteProperty(browser, 'matchMedia');
  }
});

it('usa los valores predeterminados si falla la lectura del almacenamiento', async () => {
  vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
    throw new Error('Restringido');
  });
  const settings = TestBed.inject(Appearance);
  vi.spyOn(auth, 'restore').mockReturnValue(of(profile));
  vi.spyOn(auth, 'profile').mockReturnValue(profile);
  const harness = await RouterTestingHarness.create('/perfil');
  harness.detectChanges();
  expect(settings.theme()).toBe('system');
  expect(settings.collapsed()).toBe(false);
});

it('respeta las preferencias de tema y cambia el foco del menú de teclado', async () => {
  const appearance = TestBed.inject(Appearance);
  vi.spyOn(auth, 'restore').mockReturnValue(of(profile));
  vi.spyOn(auth, 'profile').mockReturnValue(profile);
  const harness = await RouterTestingHarness.create('/perfil');
  const main = harness.fixture.debugElement.query(By.directive(MainLayout))
    .componentInstance as MainLayout;
  const panel = harness.routeNativeElement!;
  const button = panel.querySelector<HTMLButtonElement>('.mobile-menu')!;
  expect(panel.querySelector('a[href="/roles"]')).toBeNull();
  expect(panel.querySelector('a[href="/auditoria"]')).toBeTruthy();
  button.click();
  harness.detectChanges();
  expect(button.getAttribute('aria-expanded')).toBe('true');
  document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
  harness.detectChanges();
  expect(button.getAttribute('aria-expanded')).toBe('false');
  button.click();
  button.click();
  button.click();
  main['navigateFromMenu']();
  expect(main['mobileOpen']()).toBe(false);
  panel.querySelector<HTMLButtonElement>('.desktop-menu')!.click();
  harness.detectChanges();
  expect(appearance.collapsed()).toBe(true);
  const dialog = harness.fixture.debugElement.query(By.directive(PreferencesDialog))
    .componentInstance as PreferencesDialog;
  const modal = vi.fn();
  Object.defineProperty(panel.querySelector('dialog')!, 'showModal', { value: modal });
  dialog.open();
  expect(modal).toHaveBeenCalledOnce();
  dialog['form'].controls.theme.setValue('dark');
  dialog['save']();
  harness.detectChanges();
  expect(appearance.dark()).toBe(true);
  main['logout']();
  http.expectOne('/api/auth/logout').flush(null, { status: 503, statusText: 'Unavailable' });
  expect(main['logoutFailure']()).toBe(true);
  await harness.navigateByUrl('/jerarquia');
  http.expectOne('/api/users/hierarchy').flush({ managers: [], subordinates: [] });
  harness.detectChanges();
  expect(main['pageLabel']()).toBe('Jerarquía');
  main['closeMobile']();
  main['navigateFromMenu']();
  expect(main['mobileOpen']()).toBe(false);
  localStorage.removeItem('cmmc.theme');
  localStorage.removeItem('cmmc.sidebar');
});

it('muestra la disponibilidad del servicio y reutiliza la última medición', async () => {
  vi.spyOn(auth, 'restore').mockReturnValue(of(profile));
  vi.spyOn(auth, 'profile').mockReturnValue(profile);
  const harness = await RouterTestingHarness.create('/');
  const monitor = TestBed.inject(SystemMonitor);
  await harness.fixture.whenStable();
  TestBed.tick();
  http.expectOne('/api/system/status').flush({
    api: 'available',
    database: 'available',
    overall: 'available',
    checkedAtUtc: new Date().toISOString(),
  });
  harness.detectChanges();
  expect(harness.routeNativeElement?.textContent).toContain('Disponible');
  await harness.navigateByUrl('/estado');
  http.expectOne('/api/system/status').flush({
    api: 'available',
    database: 'unavailable',
    overall: 'unavailable',
    checkedAtUtc: new Date().toISOString(),
  });
  harness.detectChanges();
  expect(harness.routeNativeElement?.textContent).toContain('No disponible');
  await harness.navigateByUrl('/');
  expect(monitor.history()).toHaveLength(2);
});

it('mantiene la página de inicio disponible para una cuenta sin acceso al monitor', async () => {
  const limited = { ...profile, permissions: [] };
  vi.spyOn(auth, 'restore').mockReturnValue(of(limited));
  vi.spyOn(auth, 'profile').mockReturnValue(limited);
  const harness = await RouterTestingHarness.create('/');
  expect(harness.routeNativeElement?.querySelector('a[href="/estado"]')).toBeNull();
  expect(TestBed.inject(SystemMonitor).latest()).toBeNull();
});

it('cancela llamadas superpuestas y conserva solo los cinco resultados más recientes', () => {
  const monitor = TestBed.inject(SystemMonitor);
  expect(monitor.latest()).toBeNull();
  monitor.refresh();
  const pending = http.expectOne('/api/system/status');
  monitor.refresh();
  expect(pending.cancelled).toBe(true);
  const current = http.expectOne('/api/system/status');
  expect(current.request.headers.get('Accept')).toBe('application/json');
  monitor.cancel();
  expect(current.cancelled).toBe(true);
  expect(monitor.loading()).toBe(false);
  for (let i = 0; i < 6; i++) {
    monitor.refresh();
    http.expectOne('/api/system/status').flush({}, { status: 500, statusText: 'Unavailable' });
  }
  expect(monitor.history()).toHaveLength(5);
  expect(monitor.latest()?.error).toContain('válida');
  monitor.refresh();
  http.expectOne('/api/system/status').error(new ProgressEvent('error'));
  expect(monitor.latest()?.error).toContain('conectar');
  vi.useFakeTimers();
  monitor.refresh();
  const stalled = http.expectOne('/api/system/status');
  vi.advanceTimersByTime(6001);
  expect(stalled.cancelled).toBe(true);
  expect(monitor.latest()?.error).toContain('tiempo');
});

it('evita exponer detalles técnicos recibidos de un proveedor inesperado', () => {
  const monitor = TestBed.inject(SystemMonitor);
  const api = TestBed.inject(SystemApi);
  const send = vi
    .spyOn(api, 'check')
    .mockReturnValueOnce(throwError(() => new Error('SQL interno')))
    .mockReturnValueOnce(throwError(() => new ApiFailure('Sin conexión')));
  monitor.refresh();
  expect(monitor.latest()?.error).not.toContain('SQL interno');
  monitor.refresh();
  expect(monitor.latest()?.error).toBe('Sin conexión');
  expect(send).toHaveBeenCalledTimes(2);
});

it('evita pedir una segunda medición al iniciar con una consulta pendiente', async () => {
  vi.spyOn(auth, 'restore').mockReturnValue(of(profile));
  vi.spyOn(auth, 'profile').mockReturnValue(profile);
  const monitor = TestBed.inject(SystemMonitor);
  monitor.refresh();
  const current = http.expectOne('/api/system/status');
  const harness = await RouterTestingHarness.create('/');
  await harness.navigateByUrl('/estado');
  expect(current.cancelled).toBe(false);
  current.flush({}, { status: 503, statusText: 'Unavailable' });
  expect(monitor.latest()?.error).toBeTruthy();
});
