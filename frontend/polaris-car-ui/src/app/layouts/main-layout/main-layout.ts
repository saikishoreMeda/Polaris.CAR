import { Component, inject, input, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { ApiService, apiError } from '../../core/services/api.service';
import { SessionService } from '../../core/services/session.service';

@Component({ selector: 'car-header', imports: [MatButtonModule], template: `
  <header class="top"><strong>Polaris <span>CAR Management</span></strong>
    <div>@if (mock()) { <span class="mode">Development mock mode</span> }
      <button mat-button [disabled]="busy()" (click)="signOut()">Sign out</button>@if (error()) { <span role="alert">{{ error() }}</span> }
    </div>
  </header>
` })
export class Header {
  readonly mock = input(false);
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly api = inject(ApiService);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  signOut() {
    this.busy.set(true);
    this.error.set('');
    const clear = () => {
      this.session.user.set(null);
      void this.router.navigateByUrl('/login');
    };
    this.api.logout().subscribe({
      next: clear,
      error: (error: { status?: number }) => {
        this.busy.set(false);
        if (error.status === 401) clear();
        else this.error.set(apiError(error, 'Sign-out failed.'));
      },
    });
  }
}

@Component({ selector: 'car-sidebar', imports: [RouterLink, RouterLinkActive], template: `
  <nav class="sidebar" aria-label="Main navigation">
    <a routerLink="/dashboard" routerLinkActive="active">Overview</a>
    <a routerLink="/cars" routerLinkActive="active">CAR register</a>
  </nav>
` })
export class Sidebar {}

@Component({ imports: [Header, Sidebar, RouterOutlet], template: `
  <car-header [mock]="api.mock" />
  <div class="shell"><car-sidebar /><main class="workspace"><router-outlet /></main></div>
` })
export class MainLayout { protected readonly api = inject(ApiService); }
