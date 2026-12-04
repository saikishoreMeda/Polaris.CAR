import { Component, inject, input } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { ApiService } from '../../core/services/api.service';
import { SessionService } from '../../core/services/session.service';

@Component({ selector: 'car-header', imports: [MatButtonModule], template: `
  <header class="top"><strong>Polaris <span>CAR Management</span></strong>
    <div>@if (mock()) { <span class="mode">Development mock mode</span> }
      <button mat-button (click)="signOut()">Sign out</button>
    </div>
  </header>
` })
export class Header {
  readonly mock = input(false);
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  signOut() {
    this.session.user.set(null);
    void this.router.navigateByUrl('/login');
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
