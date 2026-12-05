import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon } from './icon';

@Component({
  imports: [Icon, RouterLink],
  template: `
    <section class="card error-page">
      <div class="card-body text-center">
        <span class="icon-tile" aria-hidden="true"><app-icon name="book" /></span>
        <p class="text-secondary mt-4">Error 404</p>
        <h1>Página no encontrada</h1>
        <p class="text-secondary">Revisa la dirección o vuelve al panel de control.</p>
        <a class="btn btn-primary mt-2" routerLink="/"><app-icon name="arrow-left" /> Ir al panel</a>
      </div>
    </section>
  `,
})
export class NotFound {}
