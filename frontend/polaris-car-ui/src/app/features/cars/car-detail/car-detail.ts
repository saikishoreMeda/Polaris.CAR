import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, combineLatest, finalize, forkJoin, Observable, of, startWith, Subject, switchMap } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { AllowedTransitionResponse, CarAttachmentResponse, CarHistoryResponse, CarResponse, CarUserOption } from '../../../core/models/contracts';
import { ApiService, apiError } from '../../../core/services/api.service';
import { SessionService } from '../../../core/services/session.service';
import { AuditTimeline, Badge, Breadcrumb, ConfirmationDialog, EmptyState, ErrorMessage, LoadingIndicator, WorkflowStepper } from '../../../shared/components/ui';

interface Detail {
  car: CarResponse;
  history: CarHistoryResponse[];
  files: CarAttachmentResponse[];
  actions: AllowedTransitionResponse[];
  people: CarUserOption[];
}

@Component({ imports: [RouterLink, FormsModule, MatButtonModule, MatDialogModule, AuditTimeline, Badge, Breadcrumb, EmptyState, ErrorMessage, LoadingIndicator, WorkflowStepper], template: `
  <car-breadcrumb label="Workspace / CAR register / Detail" />
  @if (error()) { <car-error [message]="error()" /> }
  @if (detail(); as data) {
    <div class="page-heading"><div><p class="muted">{{ data.car.carNumber }}</p><h1>{{ data.car.title }}</h1></div>
      <div class="actions">
        @if (canEditDraft(data.car)) { <a mat-flat-button [routerLink]="['/cars', data.car.id, 'edit']">Edit draft</a> }
        <a mat-stroked-button routerLink="/cars">Back to register</a>
      </div>
    </div>
    <section class="panel">
      <div class="actions"><car-badge [value]="data.car.severity" /><car-badge [value]="data.car.status" /></div>
      <p>{{ data.car.description }}</p>
      <dl class="facts"><div><dt>Plant</dt><dd>{{ data.car.plant }}</dd></div><div><dt>Line</dt><dd>{{ data.car.line || '—' }}</dd></div><div><dt>Part number</dt><dd>{{ data.car.partNumber || '—' }}</dd></div><div><dt>Owner</dt><dd>{{ display(data.car.ownerId) }}</dd></div><div><dt>Approver</dt><dd>{{ display(data.car.approverId) }}</dd></div><div><dt>Due date</dt><dd>{{ data.car.dueDate || '—' }}</dd></div></dl>
    </section>
    <section class="panel">
      <h2>Workflow</h2><car-stepper [status]="data.car.status" />
      @if (data.car.cancellationComment) { <p>{{ data.car.cancellationComment }}</p> }
      <div class="actions">
        @for (action of data.actions; track action.targetStatus) {
          <button type="button" mat-stroked-button [disabled]="busy()" (click)="transition(data.car, action)">{{ action.label }}</button>
        }
        @if (busy()) { <car-loading /> }
        <button type="button" mat-button [disabled]="busy()" (click)="reload()">Refresh</button>
      </div>
      @if (isApprover() && mutable(data.car) && data.car.status !== 'Draft') {
        <label>New owner <select [ngModel]="owner()" (ngModelChange)="owner.set($event)">
          <option value="">Select owner</option>
          @for (person of data.people; track person.id) { <option [value]="person.id">{{ person.displayName }}</option> }
        </select></label>
        <button mat-stroked-button [disabled]="!owner() || owner() === data.car.ownerId || busy()" (click)="reassign(data.car)">Reassign owner</button>
      }
    </section>
    <div class="grid-two">
      @for (field of fields; track field.key) {
        <section class="panel"><h2>{{ field.label }}</h2>
          @if (canEdit(data.car, field.status)) {
            <label>{{ field.label }} <textarea maxlength="4000" [ngModel]="notes()" (ngModelChange)="notes.set($event)"></textarea></label>
            <button type="button" mat-flat-button [disabled]="busy()" (click)="saveNotes(data.car, field.key)">Save {{ field.label.toLowerCase() }}</button>
          } @else { <p>{{ data.car[field.key] || 'Awaiting details' }}</p> }
        </section>
      }
    </div>
    <div class="grid-two">
      <section class="panel"><h2>Attachments</h2>
        @for (file of data.files; track file.id) {
          <div class="actions">
            <button mat-button type="button" [disabled]="busy()" (click)="download(data.car, file)">{{ file.fileName }}</button>
            <span>{{ file.sizeBytes }} bytes</span>
            @if (mutable(data.car) && (isApprover() || file.uploadedBy === session.user()?.userId)) {
              <button mat-button type="button" [disabled]="busy()" (click)="remove(data.car, file)">Remove</button>
            }
          </div>
        }
        @empty { <car-empty message="No attachments." /> }
        @if (canUpload(data.car)) {
          <label>Evidence file <input type="file" [disabled]="busy()"
            accept=".jpg,.jpeg,.png,.heic,.pdf,.docx,.xlsx,.pptx,.txt,.csv" (change)="upload(data.car, $event)"></label>
                    <p class="muted">Up to 25 MiB per file and 20 files per CAR.</p>
          @if (uploadPercentage(); as percentage) {
            <progress max="100" [value]="percentage" aria-label="Attachment upload progress"></progress>
          }
        }
      </section>
      <section class="panel"><h2>Audit history</h2><car-timeline [entries]="data.history" /></section>
    </div>
  } @else if (!error()) { <car-loading /> }
` })
export class CarDetail {
  private readonly dialog = inject(MatDialog);
  private readonly api = inject(ApiService);
  protected readonly session = inject(SessionService);
  private readonly refresh = new Subject<void>();
  protected readonly detail = signal<Detail | null>(null);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly uploadPercentage = signal<number | null>(null);
  protected readonly notes = signal('');
  protected readonly owner = signal('');
  protected readonly fields = [
    { key: 'containmentAction', label: 'Containment action', status: 'Containment' },
    { key: 'rootCause', label: 'Root cause', status: 'RootCauseAnalysis' },
    { key: 'correctiveActionPlan', label: 'Corrective action plan', status: 'CorrectiveAction' },
    { key: 'verificationNotes', label: 'Verification notes', status: 'Verification' },
  ] as const;

  constructor() {
    combineLatest([inject(ActivatedRoute).paramMap, this.refresh.pipe(startWith(undefined))]).pipe(
      switchMap(([params]) => {
        const id = params.get('id') ?? '';
        return forkJoin({ car: this.api.detail(id), history: this.api.history(id), files: this.api.attachments(id),
          actions: this.api.allowed(id), people: this.api.assignees() }).pipe(catchError(error => {
          this.error.set(apiError(error, 'The CAR could not be loaded.'));
          return of(null);
        }));
      }),
      takeUntilDestroyed(inject(DestroyRef)),
    ).subscribe(data => {
      this.detail.set(data);
      this.owner.set(data?.car.ownerId ?? '');
      const field = this.fields.find(field => data && field.status === data.car.status);
      this.notes.set(data && field ? data.car[field.key] ?? '' : '');
    });
  }

  display(id?: string | null) {
    return this.detail()?.people.find(user => user.id === id)?.displayName ?? id ?? 'Unassigned';
  }
  isApprover() { return !this.api.mock && this.session.user()?.roles.includes('Car.Approver') === true; }
  private isOwner(car: CarResponse) {
    const user = this.session.user();
    return user?.userId === car.ownerId && (user?.roles.includes('Car.Owner') || this.isApprover());
  }
  mutable(car: CarResponse) { return car.status !== 'Closed' && car.status !== 'Cancelled'; }
  canEditDraft(car: CarResponse) { return !this.api.mock && car.status === 'Draft' && car.initiatorId === this.session.user()?.userId; }
  canEdit(car: CarResponse, status: string) {
    return !this.api.mock && car.status === status && (status === 'Verification' ? this.isApprover() : this.isOwner(car));
  }
  canUpload(car: CarResponse) {
    return !this.api.mock && this.mutable(car) && (this.isApprover() || this.isOwner(car) || car.initiatorId === this.session.user()?.userId);
  }

  reload() {
    this.error.set('');
    this.refresh.next();
  }
  saveNotes(car: CarResponse, field: typeof this.fields[number]['key']) {
    this.run(this.api.update(car.id, { ...car, [field]: this.notes() }));
  }
  transition(car: CarResponse, action: AllowedTransitionResponse) {
    const submit = (comment?: string) =>
      this.run(this.api.transition(car.id, { targetStatus: action.targetStatus, rowVersion: car.rowVersion, comment }));
    if (!action.requiresComment) { submit(); return; }
    this.dialog.open(ConfirmationDialog, { data: { title: action.label, requiresComment: true } }).afterClosed()
      .subscribe(result => { if (typeof result === 'string') submit(result); });
  }
  reassign(car: CarResponse) {
    this.run(this.api.reassign(car.id, { ownerId: this.owner(), rowVersion: car.rowVersion }));
  }
  upload(car: CarResponse, event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    if (file.size < 1 || file.size > 25 * 1024 * 1024) {
      this.error.set('Choose a non-empty file no larger than 25 MiB.');
      return;
    }
    this.uploadPercentage.set(1);
    this.run(this.api.upload(car.id, file, percentage => this.uploadPercentage.set(percentage))
      .pipe(finalize(() => this.uploadPercentage.set(null))));
  }
  download(car: CarResponse, file: CarAttachmentResponse) {
    this.run(this.api.download(car.id, file.id), blob => {
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = file.fileName;
      link.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    });
  }
  remove(car: CarResponse, file: CarAttachmentResponse) {
    this.dialog.open(ConfirmationDialog, { data: { title: 'Remove attachment' } }).afterClosed()
      .subscribe(result => { if (result === true) this.run(this.api.remove(car.id, file.id)); });
  }
  private run<T>(operation: Observable<T>, complete: (value: T) => void = () => this.reload()) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    operation.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: complete,
      error: error => this.error.set(apiError(error, 'The CAR action could not be completed.')),
    });
  }
}
