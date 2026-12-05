import { Component, input } from '@angular/core';
import { CheckResult } from '../core/services/system-monitor';
import { Icon, IconName } from './icon';
import { StatusBadge } from './status-badge';

@Component({
  selector: 'app-service-summary',
  imports: [Icon, StatusBadge],
  styles: [':host { display: block; }'],
  template: `
    <section class="metric-grid" aria-label="Disponibilidad" [attr.aria-busy]="busy()">
      @for (service of services; track service.key) {
        <article class="card metric-card">
          <div class="card-body">
            <span class="icon-tile"><app-icon [name]="service.icon" /></span>
            <div class="metric-copy"><h2>{{ service.label }}</h2><p>{{ service.detail }}</p></div>
            <app-status-badge [state]="result()?.[service.key] ?? 'unknown'" />
          </div>
        </article>
      }
    </section>
  `,
})
export class ServiceSummary {
  readonly result = input<CheckResult | null>(null);
  readonly busy = input(false);

  protected readonly services: ReadonlyArray<{
    key: 'overall' | 'api' | 'database';
    label: string;
    detail: string;
    icon: IconName;
  }> = [
    { key: 'overall', label: 'Sistema', detail: 'Disponibilidad general', icon: 'activity' },
    { key: 'api', label: 'API', detail: 'Servicio ASP.NET Core', icon: 'server' },
    { key: 'database', label: 'SQL Server', detail: 'Base de datos cmmcDB', icon: 'database' },
  ];
}
