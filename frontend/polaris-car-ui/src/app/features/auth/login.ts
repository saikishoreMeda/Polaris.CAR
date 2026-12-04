import { Component, inject, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { ApiService, apiError } from '../../core/services/api.service';
import { SessionService } from '../../core/services/session.service';
import { ErrorMessage } from '../../shared/components/ui';

@Component({ imports: [ReactiveFormsModule, MatButtonModule, ErrorMessage], template: `
  <main class="login-page">
    <section class="login-card">
      <p class="brand">POLARIS</p>
      <h1>CAR Management</h1>
      @if (api.mock) { <p class="mode">Development mock mode</p> }
      <form [formGroup]="form" (ngSubmit)="submit()">
        <label>Username or email <input formControlName="usernameOrEmail" autocomplete="username" required></label>
        @if (form.controls.usernameOrEmail.touched && form.controls.usernameOrEmail.invalid) { <car-error message="Enter a username or email." /> }
        <label>Password <input formControlName="password" type="password" autocomplete="current-password" required></label>
        @if (form.controls.password.touched && form.controls.password.invalid) { <car-error message="Enter a password." /> }
        @if (error()) { <car-error [message]="error()" /> }
        <button mat-flat-button type="submit" [disabled]="busy()">{{ busy() ? 'Signing in…' : 'Sign in' }}</button>
      </form>
      @if (api.mock) { <button mat-button type="button" (click)="preview()">Open demo workspace</button> }
    </section>
  </main>
` })
export class Login {
  protected readonly api = inject(ApiService);
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    usernameOrEmail: ['', Validators.required], password: ['', Validators.required],
  });
  submit() {
    this.form.markAllAsTouched();
    if (this.form.valid) this.signIn(this.form.getRawValue());
  }
  preview() {
    if (this.api.mock) this.signIn({ usernameOrEmail: 'demo', password: '' });
  }
  private signIn(credentials: { usernameOrEmail: string; password: string }) {
    this.error.set('');
    if (this.busy()) return;
    this.busy.set(true);
    this.api.login(credentials).pipe(finalize(() => this.busy.set(false))).subscribe({
      next: user => {
        this.session.user.set(user);
        void this.router.navigateByUrl('/dashboard');
      },
      error: (error: { status?: number }) => {
        if (error.status === 401) {
          this.error.set('Invalid sign-in credentials. Use a Polaris account.');
        } else if (error.status === 502 || error.status === 503 || error.status === 504) {
          this.error.set('The development proxy could not connect to the API. Check its HTTPS certificate and port.');
        } else {
          this.error.set(apiError(error, 'Sign-in failed. Check the API response.'));
        }
      },
    });
  }
}
