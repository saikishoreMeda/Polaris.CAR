import { Routes } from '@angular/router';
import { sessionGuard } from './core/guards/session.guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/auth/login').then(m => m.Login) },
  {
    path: '', canActivate: [sessionGuard],
    loadComponent: () => import('./layouts/main-layout/main-layout').then(m => m.MainLayout),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', loadComponent: () => import('./features/dashboard/dashboard').then(m => m.Dashboard) },
      { path: 'cars', loadComponent: () => import('./features/cars/car-list/car-list').then(m => m.CarList) },
      { path: 'cars/new', loadComponent: () => import('./features/cars/car-create/car-create').then(m => m.CarCreate) },
      { path: 'cars/:id/edit', loadComponent: () => import('./features/cars/car-create/car-create').then(m => m.CarCreate) },
      { path: 'cars/:id', loadComponent: () => import('./features/cars/car-detail/car-detail').then(m => m.CarDetail) },
    ],
  },
  { path: '**', redirectTo: '' },
];
