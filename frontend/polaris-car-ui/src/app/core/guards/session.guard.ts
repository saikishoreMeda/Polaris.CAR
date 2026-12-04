import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of, tap } from 'rxjs';
import { ApiService } from '../services/api.service';
import { SessionService } from '../services/session.service';

export const sessionGuard: CanActivateFn = () => {
  const session = inject(SessionService);
  const api = inject(ApiService);
  const redirect = inject(Router).createUrlTree(['/login']);
  if (session.user()) return true;
  if (api.mock) return redirect;
  return api.session().pipe(
    tap(user => session.user.set(user)),
    map(() => true),
    catchError(() => of(redirect)),
  );
};
