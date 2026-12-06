import { DatePipe } from '@angular/common';
import { afterNextRender, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { environment } from '../../../environments/environment';
import { SystemMonitor } from '../../core/services/system-monitor';
import { PermissionService } from '../../core/security/auth.service';
import { Icon } from '../../shared/icon';
import { ServiceSummary } from '../../shared/service-summary';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  imports: [DatePipe, Icon, RouterLink, ServiceSummary, StatusBadge],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  protected readonly monitor = inject(SystemMonitor);
  protected readonly urls = environment;
  protected readonly permissions = inject(PermissionService);

  constructor() {
    afterNextRender(() => {
      if (this.permissions.allows('SystemStatus.Read') && !this.monitor.latest() && !this.monitor.loading()) {
        this.monitor.refresh();
      }
    });
  }
}
