import { afterNextRender, Component, ElementRef, inject, Injector, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { Appearance } from '../../core/services/appearance';
import { AuthService, PermissionService } from '../../core/security/auth.service';
import { SystemMonitor } from '../../core/services/system-monitor';
import { Icon } from '../../shared/icon';
import { PreferencesDialog } from '../../shared/preferences-dialog';

@Component({
  imports: [Icon, PreferencesDialog, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.scss',
  host: { '(document:keydown.escape)': 'closeMobile()' },
})
export class MainLayout {
  protected readonly appearance = inject(Appearance);
  protected readonly auth = inject(AuthService);
  protected readonly permissions = inject(PermissionService);
  protected readonly logoutFailure = signal(false);
  protected readonly links = [
    { path: '/estado', name: 'Estado del sistema', icon: 'activity', permission: 'SystemStatus.Read' },
    { path: '/perfil', name: 'Mi perfil', icon: 'home' },
    { path: '/seguridad', name: 'Mi seguridad', icon: 'settings' },
    { path: '/sesiones', name: 'Mis sesiones', icon: 'clock', permission: 'Sessions.ReadOwn' },
    { path: '/actividad', name: 'Mi actividad', icon: 'book', permission: 'Audit.ReadOwn' },
    { path: '/usuarios', name: 'Usuarios', icon: 'device-desktop', permission: 'Users.Read' },
    { path: '/roles', name: 'Roles y permisos', icon: 'stack-2', permission: 'Roles.Read' },
    { path: '/jerarquia', name: 'Jerarquía', icon: 'server', permission: 'Users.Read' },
    { path: '/auditoria', name: 'Auditoría', icon: 'book', permission: 'Audit.ReadHierarchy', alternative: 'Audit.ReadAll' },
    { path: '/configuracion', name: 'Configuración', icon: 'settings', permission: 'Settings.Read' },
  ] as const;
  protected readonly monitor = inject(SystemMonitor);
  protected readonly preferences = viewChild.required(PreferencesDialog);
  private readonly mobileButton = viewChild.required<ElementRef<HTMLButtonElement>>('mobileButton');
  private readonly firstLink = viewChild.required<ElementRef<HTMLAnchorElement>>('firstLink');
  private readonly mainContent = viewChild.required<ElementRef<HTMLElement>>('mainContent');
  private readonly injector = inject(Injector);
  protected readonly mobileOpen = signal(false);
  protected readonly toggle = (value: boolean) => !value;
  protected readonly themeLabels = { system: 'Sistema', light: 'Claro', dark: 'Oscuro' };
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly pageLabel = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.readLabel()),
    ),
    { initialValue: this.readLabel() },
  );

  protected closeMobile(): void {
    if (!this.mobileOpen()) return;
    this.mobileOpen.set(false);
    this.mobileButton().nativeElement.focus();
  }

  protected toggleMobile(): void {
    if (this.mobileOpen()) {
      this.closeMobile();
      return;
    }

    this.mobileOpen.set(true);
    afterNextRender(() => this.firstLink().nativeElement.focus(), { injector: this.injector });
  }

  protected navigateFromMenu(): void {
    if (!this.mobileOpen()) return;
    this.mobileOpen.set(false);
    this.mainContent().nativeElement.focus();
  }

  protected canSee(link: { path: string; permission?: string; alternative?: string }): boolean {
    return !!this.auth.profile() && (!link.permission || this.permissions.allows(link.permission) ||
      !!link.alternative && this.permissions.allows(link.alternative));
  }

  protected logout(): void {
    this.logoutFailure.set(false);
    this.auth.logout().subscribe({ error: () => this.logoutFailure.set(true) });
  }

  private readLabel(): string {
    const label: unknown = this.route.firstChild?.snapshot?.data['label'];
    return typeof label === 'string' ? label : 'Panel de control';
  }
}
