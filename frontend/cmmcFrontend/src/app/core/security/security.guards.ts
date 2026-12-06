import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return auth.restore().pipe(
    map((profile) => {
      if (!profile) return router.createUrlTree(['/ingresar']);
      if (profile.mustChangePassword && route.routeConfig?.path !== 'cambiar-clave') {
        return router.createUrlTree(['/cambiar-clave']);
      }

      return true;
    }),
  );
};

export const permissionGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const required = route.data['permissions'] as string[] | undefined;
  return auth.restore().pipe(
    map((profile) => {
      if (!profile) return router.createUrlTree(['/ingresar']);
      if (profile.mustChangePassword) return router.createUrlTree(['/cambiar-clave']);
      return !required || required.some((permission) => profile.permissions.includes(permission))
        ? true
        : router.createUrlTree(['/acceso-denegado']);
    }),
  );
};
