import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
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
      : this.http.post<C.LoginResponse>(this.base + '/auth/login', body, { withCredentials: true });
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
  upload(id: string, file: File) {
    const body = new FormData();
    body.append('file', file);
    return this.write<C.CarAttachmentResponse>('POST', this.path(id) + '/attachments', body);
  }
  download(id: string, attachmentId: string) {
    return this.mock ? this.pending<Blob>() : this.http.get(this.base + this.attachmentPath(id, attachmentId), { responseType: 'blob', withCredentials: true });
  }
  remove(id: string, attachmentId: string) { return this.write<void>('DELETE', this.attachmentPath(id, attachmentId)); }

  private path(id: string) { return this.cars + '/' + encodeURIComponent(id); }
  private attachmentPath(id: string, attachmentId: string) { return this.path(id) + '/attachments/' + encodeURIComponent(attachmentId); }
  private get<T>(path: string, params?: HttpParams) { return this.http.get<T>(this.base + path, { params, withCredentials: true }); }
  private pending<T>() { return throwError(() => new Error('This operation is scheduled for Phase 2.')) as Observable<T>; }
  private write<T>(method: string, path: string, body?: object) {
    return this.mock ? this.pending<T>() : this.http.request<T>(method, this.base + path, { body, withCredentials: true });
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
