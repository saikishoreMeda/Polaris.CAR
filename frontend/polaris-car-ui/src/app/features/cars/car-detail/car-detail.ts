import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, forkJoin, of, switchMap } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { CarAttachmentResponse, CarHistoryResponse, CarResponse } from '../../../core/models/contracts';
import { ApiService } from '../../../core/services/api.service';
import { AuditTimeline, Badge, Breadcrumb, ConfirmationDialog, EmptyState, ErrorMessage, FileUpload, LoadingIndicator, WorkflowStepper } from '../../../shared/components/ui';

@Component({ imports: [RouterLink, MatButtonModule, MatDialogModule, AuditTimeline, Badge, Breadcrumb, EmptyState, ErrorMessage, FileUpload, LoadingIndicator, WorkflowStepper], template: `
  <car-breadcrumb label="Workspace / CAR register / Detail" />
  @if (detail(); as data) {
    <div class="page-heading"><div><p class="muted">{{ data.car.carNumber }}</p><h1>{{ data.car.title }}</h1></div><a mat-stroked-button routerLink="/cars">Back to register</a></div>
    <section class="panel">
      <div class="actions"><car-badge [value]="data.car.severity" /><car-badge [value]="data.car.status" /></div>
      <p>{{ data.car.description }}</p>
      <dl class="facts"><div><dt>Plant</dt><dd>{{ data.car.plant }}</dd></div><div><dt>Line</dt><dd>{{ data.car.line || '—' }}</dd></div><div><dt>Part number</dt><dd>{{ data.car.partNumber || '—' }}</dd></div><div><dt>Owner</dt><dd>{{ data.car.ownerId || 'Unassigned' }}</dd></div><div><dt>Approver</dt><dd>{{ data.car.approverId || 'Unassigned' }}</dd></div><div><dt>Due date</dt><dd>{{ data.car.dueDate || '—' }}</dd></div></dl>
    </section>
    <section class="panel">
      <h2>Workflow</h2><car-stepper [status]="data.car.status" />
      <div class="actions"><button mat-flat-button disabled>Advance workflow</button><button mat-stroked-button (click)="confirm('Reject CAR')">Preview rejection</button><button mat-stroked-button (click)="confirm('Cancel CAR')">Preview cancellation</button></div>
    </section>
    <div class="grid-two">
      @for (field of fields; track field.key) { <section class="panel"><h2>{{ field.label }}</h2><p>{{ data.car[field.key] || 'Awaiting details' }}</p></section> }
    </div>
    <div class="grid-two">
      <section class="panel"><h2>Attachments</h2>
        @for (file of data.files; track file.id) { <p>{{ file.fileName }} · {{ file.sizeBytes }} bytes</p> }
        @empty { <car-empty message="No attachments." /> }
        <car-upload />
      </section>
      <section class="panel"><h2>Audit history</h2><car-timeline [entries]="data.history" /></section>
    </div>
  } @else if (error()) { <car-error [message]="error()" /> } @else { <car-loading /> }
` })
export class CarDetail {
  private readonly dialog = inject(MatDialog);
  protected readonly detail = signal<{ car: CarResponse; history: CarHistoryResponse[]; files: CarAttachmentResponse[] } | null>(null);
  protected readonly error = signal('');
  protected readonly fields = [
    { key: 'containmentAction', label: 'Containment action' }, { key: 'rootCause', label: 'Root cause' },
    { key: 'correctiveActionPlan', label: 'Corrective action plan' }, { key: 'verificationNotes', label: 'Verification notes' },
  ] as const;
  constructor() {
    const api = inject(ApiService);
    inject(ActivatedRoute).paramMap.pipe(switchMap(params => {
      const id = params.get('id') ?? '';
      this.detail.set(null);
      this.error.set('');
      return forkJoin({ car: api.detail(id), history: api.history(id), files: api.attachments(id) }).pipe(catchError(() => of(null)));
    }), takeUntilDestroyed(inject(DestroyRef))).subscribe(value => {
      this.detail.set(value);
      if (!value) this.error.set('The CAR could not be loaded.');
    });
  }
  confirm(title: string) { this.dialog.open(ConfirmationDialog, { data: { title } }); }
}

