import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { CarSeverityValues, CarSourceValues } from '../../../core/models/contracts';
import { Breadcrumb, ErrorMessage } from '../../../shared/components/ui';

@Component({ imports: [ReactiveFormsModule, RouterLink, MatButtonModule, Breadcrumb, ErrorMessage], template: `
  <car-breadcrumb label="Workspace / CAR register / Create" />
  <h1>Create corrective action</h1>
  <form class="panel" [formGroup]="form">
    <h2>Issue details</h2>
    <div class="grid-two">
      <label>Title <input required maxlength="200" formControlName="title">
        @if (form.controls.title.touched && form.controls.title.invalid) { <car-error message="Title is required." /> }
      </label>
      <label>Plant <input required maxlength="150" formControlName="plant">
        @if (form.controls.plant.touched && form.controls.plant.invalid) { <car-error message="Plant is required." /> }
      </label>
      <label>Source <select formControlName="source">@for (value of sources; track value) { <option [value]="value">{{ value.replace(regex, '$1 $2') }}</option> }</select></label>
      <label>Severity <select formControlName="severity">@for (value of severities; track value) { <option [value]="value">{{ value }}</option> }</select></label>
      <label>Line <input maxlength="100" formControlName="line"></label>
      <label>Part number <input maxlength="100" formControlName="partNumber"></label>
    </div>
    <label>Description <textarea required maxlength="4000" formControlName="description"></textarea>
      @if (form.controls.description.touched && form.controls.description.invalid) { <car-error message="Description is required." /> }
    </label>
    <h2>Assignment</h2>
    <div class="grid-two">
      <label>Owner <input formControlName="ownerId"></label>
      <label>Approver <input formControlName="approverId"></label>
      <label>Due date <input type="date" formControlName="dueDate"></label>
    </div>
    <p class="muted">Saving and opening a CAR will be available in Phase 2.</p>
    <div class="actions"><button mat-flat-button disabled>Save Draft</button><button mat-stroked-button disabled>Submit / Open CAR</button><a mat-button routerLink="/cars">Cancel</a></div>
  </form>
` })
export class CarCreate {
  protected readonly regex = /([a-z])([A-Z])/g;
  protected readonly sources = CarSourceValues;
  protected readonly severities = CarSeverityValues;
  protected readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.required, Validators.maxLength(4000)]],
    plant: ['', [Validators.required, Validators.maxLength(150)]],
    source: 'InternalAudit', severity: 'Medium', line: '', partNumber: '',
    ownerId: '', approverId: '', dueDate: '',
  });
}
