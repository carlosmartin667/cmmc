import { DatePipe } from '@angular/common';
import { afterNextRender, Component, inject } from '@angular/core';
import { SystemMonitor } from '../../core/services/system-monitor';
import { Icon } from '../../shared/icon';
import { ServiceSummary } from '../../shared/service-summary';

@Component({
  imports: [DatePipe, Icon, ServiceSummary],
  templateUrl: './system-status.html',
})
export class SystemStatus {
  protected readonly monitor = inject(SystemMonitor);

  constructor() {
    afterNextRender(() => {
      if (!this.monitor.loading()) this.monitor.refresh();
    });
  }
}
