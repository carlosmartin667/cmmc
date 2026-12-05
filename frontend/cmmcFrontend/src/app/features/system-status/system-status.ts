import { Component } from '@angular/core';
import { Icon } from '../../shared/icon';

@Component({
  imports: [Icon],
  template: `
    <div class="page-heading">
      <div><h1>Estado del sistema</h1><p>Disponibilidad de la API y SQL Server.</p></div>
    </div>
    <section class="card empty-panel">
      <span class="icon-tile"><app-icon name="activity" /></span>
      <strong>Sin comprobaciones</strong>
      <p>Los resultados aparecerán cuando la conexión con la API esté configurada.</p>
    </section>
  `,
})
export class SystemStatus {}
