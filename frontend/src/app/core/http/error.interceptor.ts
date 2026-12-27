import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { catchError, throwError } from 'rxjs';

import { SessionService } from '../auth/session.service';
import { PATHS } from '../constants/paths';
import { TEXTS } from '../constants/texts';
import { toApiError } from './api-error';

/**
 * Statuses every screen reports the same way; the rest are left to the caller.
 * A failure with a 2xx status is a response body that could not be read.
 */
export const isAnnounced = (status: number) =>
  [0, 403, 404, 409].includes(status) || status >= 500 || (status >= 200 && status < 300);

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const session = inject(SessionService);
  const router = inject(Router);
  const messages = inject(MessageService);
  const announce = (detail: string, sticky = false) =>
    messages.add({ severity: 'error', summary: TEXTS.errorTitle, detail, sticky });

  return next(request).pipe(
    catchError((response: HttpErrorResponse) => {
      const error = toApiError(response);

      // Only a session held in memory can expire. Clearing it first means that
      // concurrent 401 responses produce one notice and one redirect.
      if (error.status === 401 && session.user()) {
        session.clear();
        announce(error.message, true);
        void router.navigateByUrl(PATHS.signIn);
      } else if (isAnnounced(error.status)) {
        announce(error.message);
      }

      return throwError(() => error);
    }),
  );
};
