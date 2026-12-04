import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { finalize, forkJoin, of, switchMap } from 'rxjs';
import { CarResponse, CarSeverity, CarSeverityValues, CarSource, CarSourceValues, CarUserOption } from '../../../core/models/contracts';
import { ApiService, apiError } from '../../../core/services/api.service';
import { SessionService } from '../../../core/services/session.service';
import { Breadcrumb, ErrorMessage, LoadingIndicator } from '../../../shared/components/ui';

@Component({ imports: [ReactiveFormsModule, RouterLink, MatButtonModule, Breadcrumb, ErrorMessage, LoadingIndicator], template: `
  <car-breadcrumb [label]="draft() ? 'Workspace / CAR register / Edit draft' : 'Workspace / CAR register / Create'" />
  <h1>{{ draft() ? 'Edit draft' : 'Create corrective action' }}</h1>
  @if (error()) { <car-error [message]="error()" /> }
  @if (loading()) { <car-loading /> }
  @if (ready()) {
    <form class="panel" [formGroup]="form" (ngSubmit)="save(false)">
      <h2>Issue details</h2>
      <div class="grid-two">
        <label>Title <input required maxlength="200" formControlName="title"></label>
        <label>Plant <input required maxlength="150" formControlName="plant"></label>
        <label>Source <select formControlName="source">@for (value of sources; track value) { <option [value]="value">{{ value.replace(regex, '$1 $2') }}</option> }</select></label>
        <label>Severity <select formControlName="severity">@for (value of severities; track value) { <option [value]="value">{{ value }}</option> }</select></label>
        <label>Line <input maxlength="100" formControlName="line"></label>
        <label>Part number <input maxlength="100" formControlName="partNumber"></label>
      </div>
      <label>Description <textarea required maxlength="4000" formControlName="description"></textarea></label>
      <h2>Assignment</h2>
      <div class="grid-two">
        <label>Owner <select formControlName="ownerId"><option value="">Unassigned</option>
          @for (user of owners(); track user.id) { <option [value]="user.id">{{ user.displayName }}</option> }</select></label>
        <label>Approver <select formControlName="approverId"><option value="">Unassigned</option>
          @for (user of approvers(); track user.id) { <option [value]="user.id">{{ user.displayName }}</option> }</select></label>
        <label>Due date <input type="date" formControlName="dueDate"></label>
      </div>
      @if (api.mock) { <p class="muted">Connect the API to save changes.</p> }
      <div class="actions">
        <button mat-flat-button type="submit" [disabled]="api.mock || busy()">Save Draft</button>
        <button mat-stroked-button type="button" [disabled]="api.mock || busy()" (click)="save(true)">Submit / Open CAR</button>
        <a mat-button [routerLink]="draft() ? ['/cars', draft()?.id] : ['/cars']">Cancel</a>
        @if (busy()) { <car-loading /> }
      </div>
    </form>
  }
` })
export class CarCreate {
  protected readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly session = inject(SessionService);
  protected readonly draft = signal<CarResponse | null>(null);
  protected readonly error = signal('');
  protected readonly loading = signal(true);
  protected readonly ready = signal(false);
  protected readonly busy = signal(false);
  private readonly directory = signal<CarUserOption[]>([]);
  protected readonly owners = () => this.directory();
  protected readonly approvers = () => this.directory().filter(user => user.roles.includes('Car.Approver'));
  protected readonly regex = /([a-z])([A-Z])/g;
  protected readonly sources = CarSourceValues;
  protected readonly severities = CarSeverityValues;
  protected readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.required, Validators.maxLength(4000)]],
    plant: ['', [Validators.required, Validators.maxLength(150)]],
    source: 'InternalAudit' as CarSource, severity: 'Medium' as CarSeverity, line: '', partNumber: '',
    ownerId: '', approverId: '', dueDate: '',
  });

  constructor() {
    const id = inject(ActivatedRoute).snapshot.paramMap.get('id');
    forkJoin({ people: this.api.assignees(), car: id ? this.api.detail(id) : of(null) })
      .pipe(finalize(() => this.loading.set(false))).subscribe({
        next: ({ people, car }) => {
          if (car && (car.status !== 'Draft' || car.initiatorId !== this.session.user()?.userId)) {
            this.error.set('Only the initiator can edit this draft.');
            return;
          }
          this.directory.set(people);
          if (car) {
            this.draft.set(car);
            this.form.patchValue({ ...car, ownerId: car.ownerId ?? '', approverId: car.approverId ?? '',
              line: car.line ?? '', partNumber: car.partNumber ?? '', dueDate: car.dueDate ?? '' });
          }
          this.ready.set(true);
        },
        error: error => this.error.set(apiError(error, 'The CAR form could not load.')),
      });
  }

  save(open: boolean) {
    if (this.busy() || this.api.mock) return;
    this.form.markAllAsTouched();
    const value = this.form.getRawValue();
    if (this.form.invalid || !value.title.trim() || !value.description.trim() || !value.plant.trim()) {
      this.error.set('Enter a title, description, and plant within the indicated limits.');
      return;
    }
    if (open && (!value.ownerId || !value.approverId || !value.dueDate ||
        value.dueDate < new Date().toISOString().slice(0, 10))) {
      this.error.set('Opening requires an owner, an approver, and a due date of today or later.');
      return;
    }
    this.error.set('');
    this.busy.set(true);
    const request = { ...value, ownerId: value.ownerId || null, approverId: value.approverId || null,
      dueDate: value.dueDate || null };
    const draft = this.draft();
    const save = draft ? this.api.update(draft.id, { ...request, rowVersion: draft.rowVersion }) : this.api.create(request);
    save.pipe(switchMap(car => {
      this.draft.set(car);
      return open ? this.api.transition(car.id, { targetStatus: 'Open', rowVersion: car.rowVersion }) : of(car);
    }), finalize(() => this.busy.set(false))).subscribe({
      next: car => void this.router.navigate(['/cars', car.id]),
      error: error => this.error.set(apiError(error, 'The CAR could not be saved.')),
    });
  }
}
