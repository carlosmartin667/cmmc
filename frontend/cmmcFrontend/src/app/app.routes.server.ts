import { RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  { path: 'ingresar', renderMode: RenderMode.Prerender },
  { path: 'recuperar', renderMode: RenderMode.Prerender },
  ...[
    '', 'estado', 'verificar', 'restablecer', 'confirmar-correo', 'acceso-denegado', 'sesion-expirada',
    'cambiar-clave', 'perfil', 'seguridad', 'sesiones', 'actividad', 'usuarios', 'roles', 'jerarquia',
    'auditoria', 'configuracion',
  ].map((path): ServerRoute => ({ path, renderMode: RenderMode.Client })),
  { path: '**', renderMode: RenderMode.Server, status: 404 },
];
