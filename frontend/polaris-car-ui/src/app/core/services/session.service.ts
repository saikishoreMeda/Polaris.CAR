import { Injectable, signal } from '@angular/core';
import { LoginResponse } from '../models/contracts';

@Injectable({ providedIn: 'root' })
export class SessionService {
  readonly user = signal<LoginResponse | null>(null);
}
