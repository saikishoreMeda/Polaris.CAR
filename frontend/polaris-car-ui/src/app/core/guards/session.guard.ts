import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionService } from '../services/session.service';

export const sessionGuard: CanActivateFn = () =>
  inject(SessionService).user() !== null || inject(Router).createUrlTree(['/login']);
