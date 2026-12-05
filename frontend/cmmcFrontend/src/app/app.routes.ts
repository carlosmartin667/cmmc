import { Routes } from '@angular/router';
import { MainLayout } from './layouts/main-layout/main-layout';

export const routes: Routes = [
  {
    path: '',
    component: MainLayout,
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Panel de control | CMMC',
        data: { label: 'Panel de control' },
        loadComponent: () => import('./features/dashboard/dashboard').then((page) => page.Dashboard),
      },
      {
        path: 'estado',
        title: 'Estado del sistema | CMMC',
        data: { label: 'Estado del sistema' },
        loadComponent: () =>
          import('./features/system-status/system-status').then((page) => page.SystemStatus),
      },
      {
        path: '**',
        title: 'Página no encontrada | CMMC',
        data: { label: 'Página no encontrada' },
        loadComponent: () => import('./shared/not-found').then((page) => page.NotFound),
      },
    ],
  },
];
