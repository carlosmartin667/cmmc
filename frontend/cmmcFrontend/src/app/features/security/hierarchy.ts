import { NgTemplateOutlet } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { HierarchyNode, HierarchyService } from '../../core/security/security-api';
import { PageFeedback } from './page-feedback';

@Component({
  imports: [NgTemplateOutlet],
  template: `
    <h1>Jerarquía organizacional</h1>
    @if (feedback.error()) { <p class="alert alert-danger" role="alert">{{ feedback.error() }}</p> }
    <div class="row g-3">
      <section class="col-lg-4"><div class="card"><div class="card-body">
        <h2 class="h3">Responsables</h2>
        <ul class="mb-0">@for (entry of managers(); track entry.id) { <li>{{ entry.displayName }} · Nivel {{ entry.level }}</li> } @empty { <li>Sin responsables superiores.</li> }</ul>
      </div></div></section>
      <section class="col-lg-8"><div class="card"><div class="card-body">
        <h2 class="h3">Rama de trabajo</h2>
        @if (root(); as rootEntry) { <ng-container *ngTemplateOutlet="branch; context: { $implicit: rootEntry }" /> }
      </div></div></section>
    </div>
    <ng-template #branch let-entry>
      <ul class="ps-4"><li>{{ entry.displayName }} <span class="text-secondary">Nivel {{ entry.level }}</span>
        @for (child of children().get(entry.id) ?? []; track child.id) {
          <ng-container *ngTemplateOutlet="branch; context: { $implicit: child }" />
        }
      </li></ul>
    </ng-template>
  `,
})
export class Hierarchy {
  protected readonly root = signal<HierarchyNode | null>(null);
  protected readonly managers = signal<readonly HierarchyNode[]>([]);
  protected readonly children = signal<ReadonlyMap<string | null, HierarchyNode[]>>(new Map());
  protected readonly feedback = new PageFeedback();

  constructor() {
    const service = inject(HierarchyService);
    this.feedback.run(service.read(), ({ managers, subordinates }) => {
      this.managers.set(managers);
      this.root.set(subordinates[0] ?? null);
      const grouped = new Map<string | null, HierarchyNode[]>();
      for (const entry of subordinates.slice(1)) {
        const siblings = grouped.get(entry.managerUserId) ?? [];
        siblings.push(entry);
        grouped.set(entry.managerUserId, siblings);
      }
      this.children.set(grouped);
    });
  }
}
