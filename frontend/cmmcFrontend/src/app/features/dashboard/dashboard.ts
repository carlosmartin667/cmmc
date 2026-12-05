import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon, IconName } from '../../shared/icon';

@Component({ imports: [Icon, RouterLink], templateUrl: './dashboard.html', styleUrl: './dashboard.scss' })
export class Dashboard {
  protected readonly services: ReadonlyArray<{ label: string; detail: string; icon: IconName }> = [
    { label: 'Sistema', detail: 'Disponibilidad general', icon: 'activity' },
    { label: 'API', detail: 'Servicio ASP.NET Core', icon: 'server' },
    { label: 'SQL Server', detail: 'Base de datos cmmcDB', icon: 'database' },
  ];
}
