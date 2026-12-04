import { Component, inject, signal } from '@angular/core';
import { KeyValuePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { DashboardSummaryResponse } from '../../core/models/contracts';
import { Badge, Breadcrumb, ErrorMessage, LoadingIndicator } from '../../shared/components/ui';

@Component({ imports: [Badge, Breadcrumb, ErrorMessage, LoadingIndicator, KeyValuePipe, RouterLink], template: `
  <car-breadcrumb label="Workspace / Overview" />
  <h1>Quality overview</h1>
  @if (summary(); as data) {
    <section class="metrics" aria-label="CAR counts">
      @for (metric of metrics; track metric.key) {
        <article class="panel metric" [class.risk]="metric.key === 'overdue'">
          <span>{{ metric.label }}</span><strong>{{ data[metric.key] }}</strong>
        </article>
      }
    </section>
    <div class="grid-two">
      <section class="panel"><h2>By severity</h2>
        @for (row of data.bySeverity | keyvalue; track row.key) {
          <div class="distribution"><car-badge [value]="row.key" /><meter [max]="data.total || 1" [value]="row.value" [attr.aria-label]="row.key"></meter><strong>{{ row.value }}</strong></div>
        }
      </section>
      <section class="panel"><h2>By status</h2>
        @for (row of data.byStatus | keyvalue; track row.key) {
          <div class="distribution"><car-badge [value]="row.key" /><meter [max]="data.total || 1" [value]="row.value" [attr.aria-label]="row.key"></meter><strong>{{ row.value }}</strong></div>
        }
      </section>
    </div>
    <section class="panel"><h2>Recent CARs</h2>
      @for (row of data.recent; track row.id) {
        <div class="recent"><a [routerLink]="['/cars', row.id]">{{ row.carNumber }}</a><span>{{ row.title }}</span><car-badge [value]="row.status" /></div>
      }
    </section>
  } @else if (error()) { <car-error [message]="error()" /> } @else { <car-loading /> }
` })
export class Dashboard {
  protected readonly summary = signal<DashboardSummaryResponse | null>(null);
  protected readonly error = signal('');
  protected readonly metrics = [
    { key: 'total', label: 'Total CARs' }, { key: 'active', label: 'Active CARs' },
    { key: 'closed', label: 'Closed CARs' }, { key: 'overdue', label: 'Overdue CARs' },
  ] as const;
  constructor() {
    inject(ApiService).summary().subscribe({
      next: value => this.summary.set(value), error: () => this.error.set('Dashboard could not load.'),
    });
  }
}
