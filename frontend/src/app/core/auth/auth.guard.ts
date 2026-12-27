import { inject } from '@angular/core';
import { CanActivateFn, RedirectCommand, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { PATHS } from '../constants/paths';
import { SessionService } from './session.service';

export const authGuard: CanActivateFn = (_, state) => {
  const router = inject(Router);

  return inject(SessionService)
    .ensureLoaded()
    .pipe(
      map((user) => (user ? true : router.parseUrl(PATHS.signIn))),
      catchError(() => {
        const retry = router.createUrlTree([PATHS.sessionError], {
          queryParams: { returnUrl: state.url },
        });
        // The address bar keeps the requested page, so reloading also retries it.
        return of(new RedirectCommand(retry, { skipLocationChange: true }));
      }),
    );
};
