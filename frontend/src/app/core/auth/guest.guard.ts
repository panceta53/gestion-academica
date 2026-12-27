import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { PATHS } from '../constants/paths';
import { SessionService } from './session.service';

/** The sign-in screen is only for people without a session. */
export const guestGuard: CanActivateFn = () => {
  const router = inject(Router);

  return inject(SessionService)
    .ensureLoaded()
    .pipe(
      map((user) => (user ? router.parseUrl(PATHS.dashboard) : true)),
      // When it cannot be checked, signing in is still possible.
      catchError(() => of(true)),
    );
};
