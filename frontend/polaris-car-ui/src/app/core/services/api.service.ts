import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpEventType, HttpParams, HttpResponse } from '@angular/common/http';
import { filter, map, Observable, of, switchMap, tap, throwError } from 'rxjs';
import * as C from '../models/contracts';
import { environment } from '../../../environments/environment';
import { mockCars } from './mock-data';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  readonly mock = environment.mock;
  private readonly base = environment.apiBase;
  private readonly cars = '/api/v1/cars';

  login(body: C.LoginRequest): Observable<C.LoginResponse> {
    return this.mock ? of({ userId: 'demo', displayName: 'Demo operator', roles: ['Car.Initiator'] })
      : this.write<C.LoginResponse>('POST', '/auth/login', body);
  }

  session() { return this.get<C.LoginResponse>('/auth/session'); }
  logout() { return this.mock ? of(undefined) : this.write<void>('POST', '/auth/logout'); }
  assignees() {
    if (!this.mock) return this.get<C.CarUserOption[]>(this.cars + '/assignees');
    const roles = new Map<string, Set<string>>();
    for (const car of mockCars) {
      for (const [id, role] of [[car.ownerId, 'Car.Owner'], [car.approverId, 'Car.Approver']] as const) {
        if (id) {
          const found = roles.get(id) ?? new Set<string>();
          found.add(role);
          roles.set(id, found);
        }
      }
    }
    return of([...roles].map(([id, values]) => ({ id, displayName: id, roles: [...values] })));
  }

  list(filter: C.CarFilterRequest = {}): Observable<C.PagedResponse<C.CarListResponse>> {
    if (!this.mock) {
      let params = new HttpParams();
      for (const [key, value] of Object.entries(filter)) {
        if (value != null && value !== '') params = params.set(key, value);
      }
      return this.get<C.PagedResponse<C.CarListResponse>>(this.cars, params);
    }
    const term = filter.search?.trim().toLowerCase();
    const matches = mockCars.filter(car =>
      (!term || [car.title, car.carNumber, car.partNumber].some(x => x?.toLowerCase().includes(term))) &&
      (!filter.status || car.status === filter.status) &&
      (!filter.severity || car.severity === filter.severity) &&
      (!filter.plant || car.plant === filter.plant) &&
      (!filter.ownerId || car.ownerId === filter.ownerId) &&
      (!filter.dueFrom || (car.dueDate && car.dueDate >= filter.dueFrom)) &&
      (!filter.dueTo || (car.dueDate && car.dueDate <= filter.dueTo)) &&
      (filter.overdue == null || isOverdue(car) === filter.overdue));
    const key = filter.sortBy === 'createdAt' ? 'createdAt' : 'dueDate';
    matches.sort((a, b) => (a[key] ?? '9999').localeCompare(b[key] ?? '9999') * (filter.descending ? -1 : 1));
    const page = filter.page ?? 1;
    const pageSize = filter.pageSize ?? 10;
    return of({ items: matches.slice((page - 1) * pageSize, page * pageSize).map(listRow), page, pageSize, totalCount: matches.length });
  }

  detail(id: string): Observable<C.CarResponse> {
    if (!this.mock) return this.get<C.CarResponse>(this.path(id));
    const car = mockCars.find(item => item.id === id);
    return car ? of(car) : throwError(() => new Error('CAR could not be found.'));
  }

  summary(): Observable<C.DashboardSummaryResponse> {
    if (!this.mock) return this.get<C.DashboardSummaryResponse>('/api/v1/dashboard/summary');
    return of({
      total: mockCars.length,
      active: mockCars.filter(car => car.status !== 'Closed' && car.status !== 'Cancelled' && car.status !== 'Draft').length,
      closed: mockCars.filter(car => car.status === 'Closed').length,
      overdue: mockCars.filter(isOverdue).length,
      byStatus: counts(C.CarStatusValues, 'status'),
      bySeverity: counts(C.CarSeverityValues, 'severity'),
      recent: [...mockCars].sort((a, b) => b.createdAt.localeCompare(a.createdAt)).slice(0, 5).map(listRow),
    });
  }

  create(body: C.CreateCarRequest) { return this.write<C.CarResponse>('POST', this.cars, body); }
  update(id: string, body: C.UpdateCarRequest) { return this.write<C.CarResponse>('PUT', this.path(id), body); }
  transition(id: string, body: C.CarTransitionRequest) { return this.write<C.CarResponse>('POST', this.path(id) + '/transitions', body); }
  reassign(id: string, body: C.ReassignCarRequest) { return this.write<C.CarResponse>('POST', this.path(id) + '/reassign', body); }
  allowed(id: string) { return this.mock ? of<C.AllowedTransitionResponse[]>([]) : this.get<C.AllowedTransitionResponse[]>(this.path(id) + '/allowed-transitions'); }
  history(id: string) {
    const car = mockCars.find(item => item.id === id);
    return this.mock ? of<C.CarHistoryResponse[]>(car ? [
      { id: car.id, actorId: car.initiatorId, occurredAt: car.createdAt, eventType: 'Demo record imported', newValue: car.status },
    ] : []) : this.get<C.CarHistoryResponse[]>(this.path(id) + '/history');
  }
  attachments(id: string) {
    return this.mock ? of<C.CarAttachmentResponse[]>([]) : this.get<C.CarAttachmentResponse[]>(this.path(id) + '/attachments');
  }
  upload(id: string, file: File, onProgress: (percentage: number) => void) {
    const body = new FormData();
    body.append('file', file);
    if (this.mock) return this.pending<C.CarAttachmentResponse>();
    return this.get<{ token: string }>('/auth/csrf').pipe(switchMap(({ token }) =>
      this.http.post<C.CarAttachmentResponse>(this.base + this.path(id) + '/attachments', body, {
        withCredentials: true, headers: { 'X-XSRF-TOKEN': token }, observe: 'events', reportProgress: true,
      }).pipe(
        tap(event => {
          if (event.type === HttpEventType.UploadProgress && event.total) {
            onProgress(Math.min(100, Math.round(event.loaded * 100 / event.total)));
          }
        }),
        filter((event): event is HttpResponse<C.CarAttachmentResponse> => event.type === HttpEventType.Response),
        map(response => response.body!),
      )));
  }
  download(id: string, attachmentId: string) {
    return this.mock ? this.pending<Blob>() : this.http.get(this.base + this.attachmentPath(id, attachmentId), { responseType: 'blob', withCredentials: true });
  }
  remove(id: string, attachmentId: string) { return this.write<void>('DELETE', this.attachmentPath(id, attachmentId)); }

  private path(id: string) { return this.cars + '/' + encodeURIComponent(id); }
  private attachmentPath(id: string, attachmentId: string) { return this.path(id) + '/attachments/' + encodeURIComponent(attachmentId); }
  private get<T>(path: string, params?: HttpParams) { return this.http.get<T>(this.base + path, { params, withCredentials: true }); }
  private pending<T>() { return throwError(() => new Error('This action requires a connected API.')) as Observable<T>; }
  private write<T>(method: string, path: string, body?: object) {
    if (this.mock) return this.pending<T>();
    return this.get<{ token: string }>('/auth/csrf').pipe(switchMap(({ token }) =>
      this.http.request<T>(method, this.base + path, {
        body, withCredentials: true, headers: { 'X-XSRF-TOKEN': token },
      })));
  }
}

export function isOverdue(car: C.CarListResponse): boolean {
  return !!car.dueDate && car.dueDate < new Date().toISOString().slice(0, 10) &&
    car.status !== 'Closed' && car.status !== 'Cancelled';
}

function counts<T extends string>(values: readonly T[], field: 'status' | 'severity'): Record<T, number> {
  return Object.fromEntries(values.map(value => [value, mockCars.filter(car => car[field] === value).length])) as Record<T, number>;
}

function listRow(car: C.CarResponse): C.CarListResponse {
  const { id, carNumber, title, severity, status, plant, ownerId, approverId, dueDate, createdAt } = car;
  return { id, carNumber, title, severity, status, plant, ownerId, approverId, dueDate, createdAt };
}


export function apiError(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 401) return 'Your session ended. Sign in again.';
  if (error.status === 429) return 'Too many attempts. Wait a minute and try again.';
  const errors = error.error?.errors as Record<string, string[]> | undefined;
  return (errors && Object.values(errors).flat().join(' ')) || error.error?.title || fallback;
}
