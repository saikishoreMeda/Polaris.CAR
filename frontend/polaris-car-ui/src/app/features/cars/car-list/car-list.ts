import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, map, of, startWith, Subject, switchMap } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { CarListResponse, CarSeverityValues, CarStatusValues, PagedResponse } from '../../../core/models/contracts';
import { ApiService, isOverdue } from '../../../core/services/api.service';
import { mockCars } from '../../../core/services/mock-data';
import { Badge, Breadcrumb, EmptyState, ErrorMessage, LoadingIndicator } from '../../../shared/components/ui';

@Component({ imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatPaginatorModule, Badge, Breadcrumb, EmptyState, ErrorMessage, LoadingIndicator], template: `
  <car-breadcrumb label="Workspace / CAR register" />
  <div class="page-heading"><h1>CAR register</h1><a mat-flat-button routerLink="/cars/new">Create CAR</a></div>
  <section class="panel">
    <form class="filters" [formGroup]="filters" (ngSubmit)="apply()">
      <label>Search <input formControlName="search" placeholder="Number, title or part"></label>
      <label>Status <select formControlName="status"><option value="">All statuses</option>@for (value of statuses; track value) { <option [value]="value">{{ value.replace(regex, '$1 $2') }}</option> }</select></label>
      <label>Severity <select formControlName="severity"><option value="">All severities</option>@for (value of severities; track value) { <option [value]="value">{{ value }}</option> }</select></label>
      <label>Owner <input formControlName="ownerId" list="owner-options" placeholder="Owner ID"></label>
      <datalist id="owner-options">@for (owner of owners; track owner) { <option [value]="owner"></option> }</datalist>
      <label>Due from <input type="date" formControlName="dueFrom"></label>
      <label>Due through <input type="date" formControlName="dueTo"></label>
      <label>Sort by <select formControlName="sortBy"><option value="dueDate">Due date</option><option value="createdAt">Created date</option></select></label>
      <label>Direction <select formControlName="descending"><option [ngValue]="false">Ascending</option><option [ngValue]="true">Descending</option></select></label>
      <button mat-stroked-button type="submit">Apply filters</button>
    </form>
    @if (error()) { <car-error [message]="error()" /> }
    @else if (result(); as page) {
      @if (page.items.length) {
        <div class="table-scroll"><table>
          <thead><tr><th scope="col">CAR number</th><th scope="col">Title</th><th scope="col">Severity</th><th scope="col">Status</th><th scope="col">Owner</th><th scope="col">Approver</th><th scope="col">Due date</th></tr></thead>
          <tbody>
            @for (car of page.items; track car.id) {
              <tr><td><a [routerLink]="['/cars', car.id]">{{ car.carNumber }}</a></td><td>{{ car.title }}</td><td><car-badge [value]="car.severity" /></td><td><car-badge [value]="car.status" /></td><td>{{ car.ownerId || 'Unassigned' }}</td><td>{{ car.approverId || 'Unassigned' }}</td><td [class.overdue]="overdue(car)">{{ car.dueDate || '—' }}</td></tr>
            }
          </tbody>
        </table></div>
      } @else { <car-empty message="No CARs match the selected filters." /> }
      <mat-paginator aria-label="CAR register pages" [length]="page.totalCount" [pageIndex]="page.page - 1" [pageSize]="page.pageSize" [pageSizeOptions]="[5, 10, 20]" (page)="paginate($event)" />
    } @else { <car-loading /> }
  </section>
` })
export class CarList {
  private readonly api = inject(ApiService);
  private readonly query = new Subject<{ page: number; pageSize: number }>();
  private pageSize = 10;
  protected readonly statuses = CarStatusValues;
  protected readonly severities = CarSeverityValues;
  protected readonly regex = /([a-z])([A-Z])/g;
  protected readonly owners = this.api.mock ? [...new Set(mockCars.map(car => car.ownerId).filter(Boolean))] : [];
  protected readonly result = signal<PagedResponse<CarListResponse> | null>(null);
  protected readonly error = signal('');
  protected readonly filters = inject(FormBuilder).nonNullable.group({
    search: '', status: '' as typeof CarStatusValues[number] | '',
    severity: '' as typeof CarSeverityValues[number] | '',
    ownerId: '', dueFrom: '', dueTo: '', sortBy: 'dueDate', descending: false,
  });
  private applied = this.filters.getRawValue();

  constructor() {
    this.query.pipe(startWith({ page: 1, pageSize: 10 }), switchMap(paging => {
      const filter = this.applied;
      this.error.set('');
      return this.api.list({
        ...filter, status: filter.status || null, severity: filter.severity || null, ...paging,
      }).pipe(map(value => ({ value, error: '' })), catchError(() => of({ value: null, error: 'CARs could not load.' })));
    }), takeUntilDestroyed(inject(DestroyRef))).subscribe(({ value, error }) => {
      this.result.set(value);
      this.error.set(error);
    });
  }
  protected readonly overdue = isOverdue;
  apply() {
    this.applied = this.filters.getRawValue();
    this.query.next({ page: 1, pageSize: this.pageSize });
  }
  paginate(event: PageEvent) {
    this.pageSize = event.pageSize;
    this.query.next({ page: event.pageIndex + 1, pageSize: event.pageSize });
  }
}


