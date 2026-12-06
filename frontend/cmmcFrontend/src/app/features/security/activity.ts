import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { PermissionService } from '../../core/security/auth.service';
import { AuditRow, AuditService, Page, Query } from '../../core/security/security-api';
import { PageFeedback } from './page-feedback';

@Component({
  imports: [DatePipe, FormsModule],
  templateUrl: './activity.html',
})
export class Activity {
  private readonly service = inject(AuditService);
  protected readonly permissions = inject(PermissionService);
  protected readonly own = inject(ActivatedRoute).snapshot.data['own'] === true;
  protected readonly page = signal<Page<AuditRow> | null>(null);
  protected readonly selected = signal<AuditRow | null>(null);
  protected readonly counts = signal<readonly { result: string; count: number }[]>([]);
  protected readonly feedback = new PageFeedback();
  protected filters = { userId: '', role: '', module: '', action: '', result: '', from: '', to: '', search: '', ascending: false };

  constructor() { this.load(); }

  protected load(offset = 0): void {
    const query = this.query();
    this.selected.set(null);
    this.feedback.run(this.service.list({ ...query, offset }, this.own), (value) => this.page.set(value));
    if (!this.own) {
      this.service.statistics(query).subscribe({ next: (data) => this.counts.set(data), error: () => this.counts.set([]) });
    }
  }

  protected detail(id: number): void {
    this.feedback.run(this.service.detail(id), (row) => this.selected.set(row));
  }

  protected export(): void {
    this.feedback.run(this.service.export(this.query()), (file) => {
      const url = URL.createObjectURL(file);
      const link = document.createElement('a');
      link.download = 'cmmc-audit.json';
      link.href = url;
      link.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    });
  }

  private query(): Query {
    return {
      ...this.filters,
      from: this.filters.from ? new Date(this.filters.from).toISOString() : null,
      to: this.filters.to ? new Date(this.filters.to).toISOString() : null,
    };
  }
}
