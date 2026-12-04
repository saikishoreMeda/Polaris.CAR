import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { describe, beforeEach, it, expect, vi } from 'vitest';
import { Login } from './features/auth/login';
import { ApiService } from './core/services/api.service';
import { Badge } from './shared/components/ui';

describe('Phase 1 components', () => {
  beforeEach(() => TestBed.configureTestingModule({ providers: [provideHttpClient(), provideRouter([])] }));

  it('flags missing login fields and avoids calling sign-in', () => {
    const fixture = TestBed.createComponent(Login);
    const login = vi.spyOn(TestBed.inject(ApiService), 'login');
    fixture.detectChanges();
    fixture.componentInstance.submit();
    fixture.detectChanges();

    expect(login).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Enter a username or email.');
    expect(fixture.nativeElement.textContent).toContain('Enter a password.');
  });

  it('displays a readable multiword workflow status', () => {
    const fixture = TestBed.createComponent(Badge);
    fixture.componentRef.setInput('value', 'RootCauseAnalysis');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Root Cause Analysis');
  });
});
