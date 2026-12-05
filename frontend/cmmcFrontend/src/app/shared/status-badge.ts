import { Component, computed, input } from '@angular/core';
import { ServiceState } from '../core/services/system-api';

@Component({
  selector: 'app-status-badge',
  template: `
    <span class="badge status-badge" [class.status-up]="state() === 'available'"
      [class.status-down]="state() === 'unavailable'" [class.status-neutral]="state() === 'unknown'">
      <span class="status-dot" aria-hidden="true"></span>{{ label() }}
    </span>
  `,
})
export class StatusBadge {
  readonly state = input<ServiceState>('unknown');
  protected readonly label = computed(() => ({
    available: 'Disponible',
    unavailable: 'No disponible',
    unknown: 'Sin comprobar',
  })[this.state()]);
}
