import { FormsModule } from '@angular/forms';
import { Component, inject, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { CarHistoryResponse, CarStatus, CarStatusValues } from '../../core/models/contracts';

@Component({ selector: 'car-badge', template: '<span class="badge" [attr.data-tone]="value()">{{ label() }}</span>' })
export class Badge {
  readonly value = input.required<string>();
  label() { return this.value().replace(/([a-z])([A-Z])/g, '$1 $2'); }
}

@Component({ selector: 'car-empty', template: '<p class="empty">{{ message() }}</p>' })
export class EmptyState { readonly message = input.required<string>(); }

@Component({ selector: 'car-error', template: '<p class="error" role="alert">{{ message() }}</p>' })
export class ErrorMessage { readonly message = input.required<string>(); }

@Component({ selector: 'car-loading', imports: [MatProgressSpinnerModule], template: '<mat-spinner diameter="24" aria-label="Loading" />' })
export class LoadingIndicator {}

@Component({ selector: 'car-breadcrumb', template: '<nav class="breadcrumb" aria-label="Breadcrumb">{{ label() }}</nav>' })
export class Breadcrumb { readonly label = input.required<string>(); }

@Component({ selector: 'car-stepper', template: `
  <ol class="steps" aria-label="CAR workflow">
    @for (step of steps; track step) {
      <li [attr.aria-current]="step === status() ? 'step' : null">{{ step.replace(regex, '$1 $2') }}</li>
    }
  </ol>
  @if (status() === 'Cancelled') { <p>Workflow cancelled</p> }
` })
export class WorkflowStepper {
  readonly status = input.required<CarStatus>();
  protected readonly steps = CarStatusValues.filter(status => status !== 'Cancelled');
  protected readonly regex = /([a-z])([A-Z])/g;
}

@Component({ selector: 'car-timeline', imports: [DatePipe, EmptyState], template: `
  @if (entries().length) {
    <ol class="timeline">
      @for (entry of entries(); track entry.id) {
        <li><strong>{{ entry.eventType }}</strong><br>{{ entry.actorId }} · {{ entry.occurredAt | date:'medium':'UTC' }} UTC
          @if (entry.field) { <p>{{ entry.field }}: {{ entry.oldValue ?? '—' }} → {{ entry.newValue ?? '—' }}</p> }
          @if (entry.comment) { <p>{{ entry.comment }}</p> }
        </li>
      }
    </ol>
  } @else { <car-empty message="No history has been recorded." /> }
` })
export class AuditTimeline { readonly entries = input.required<CarHistoryResponse[]>(); }

@Component({ imports: [MatDialogModule, MatButtonModule, FormsModule], template: `
  <h2 mat-dialog-title>{{ data.title }}</h2>
  @if (data.requiresComment) {
    <mat-dialog-content><label>Reason <textarea [(ngModel)]="comment" required maxlength="4000"></textarea></label></mat-dialog-content>
  }
  <mat-dialog-actions align="end">
    <button mat-button mat-dialog-close>Cancel</button>
    <button mat-flat-button [disabled]="data.requiresComment && !comment.trim()"
      [mat-dialog-close]="data.requiresComment ? comment.trim() : true">Confirm</button>
  </mat-dialog-actions>
` })
export class ConfirmationDialog {
  readonly data = inject<{ title: string; requiresComment?: boolean }>(MAT_DIALOG_DATA);
  comment = '';
}
