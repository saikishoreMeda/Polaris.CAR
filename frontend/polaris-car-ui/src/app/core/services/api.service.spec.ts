import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { ApiService } from './api.service';

describe('real CAR API transport', () => {
  beforeEach(() => TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting()],
  }));
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('uses a CSRF token and credentials when signing in', () => {
    const service = TestBed.inject(ApiService);
    const http = TestBed.inject(HttpTestingController);
    let signedIn = '';
    service.login({ usernameOrEmail: 'fixture', password: 'synthetic-input' })
      .subscribe(user => signedIn = user.userId);
    const csrf = http.expectOne('/auth/csrf');
    expect(csrf.request.withCredentials).toBe(true);
    csrf.flush({ token: 'test-token' });
    const login = http.expectOne('/auth/login');
    expect(login.request.method).toBe('POST');
    expect(login.request.withCredentials).toBe(true);
    expect(login.request.headers.get('X-XSRF-TOKEN')).toBe('test-token');
    login.flush({ userId: 'fixture', displayName: 'Fixture', roles: ['Car.Initiator'] });
    expect(signedIn).toBe('fixture');
  });

  it('passes the current row version for mutations', () => {
    const service = TestBed.inject(ApiService);
    const http = TestBed.inject(HttpTestingController);
    service.transition('test-car', { targetStatus: 'Open', rowVersion: 'AAAAAAAAAAE=' }).subscribe();
    http.expectOne('/auth/csrf').flush({ token: 'test-token' });
    const request = http.expectOne('/api/v1/cars/test-car/transitions');
    expect(request.request.body).toEqual({ targetStatus: 'Open', rowVersion: 'AAAAAAAAAAE=' });
    expect(request.request.headers.get('X-XSRF-TOKEN')).toBe('test-token');
    request.flush({});
  });
});
