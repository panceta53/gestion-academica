import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { isAllowed } from '../constants/navigation';
import { PATHS } from '../constants/paths';
import { SessionService } from './session.service';

/** Runs below `authGuard`, which has already loaded the user. Not a security boundary. */
export const roleGuard: CanActivateFn = (route) => {
  const router = inject(Router);
  const user = inject(SessionService).user();

  // The session can be cleared while the shell stays mounted, so `authGuard` does not run again.
  // Redirecting to another guarded page would loop.
  if (!user) {
    return router.parseUrl(PATHS.signIn);
  }

  return isAllowed(route.data['roles'], user.rol) ? true : router.parseUrl(PATHS.dashboard);
};
