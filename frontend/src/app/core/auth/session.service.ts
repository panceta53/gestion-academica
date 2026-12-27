import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { catchError, Observable, of, tap, throwError } from 'rxjs';

import { ApiError } from '../http/api-error';
import { SessionUser } from './session.models';

/** Without it a hanging API would leave the page blank. */
const SESSION_TIMEOUT_MS = 10_000;

/**
 * Keeps the signed-in user in memory only. The token lives in an HttpOnly cookie,
 * so after a reload the user is recovered from the server.
 */
@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  /** `undefined` until the server has been asked, `null` when there is no session. */
  private readonly current = signal<SessionUser | null | undefined>(undefined);

  readonly user = computed(() => this.current() ?? null);

  /** Emits `null` when there is no session, and fails when that could not be checked. */
  ensureLoaded(): Observable<SessionUser | null> {
    const user = this.current();
    if (user !== undefined) {
      return of(user);
    }

    return this.http.get<SessionUser>('/api/auth/me', { timeout: SESSION_TIMEOUT_MS }).pipe(
      tap((loaded) => this.current.set(loaded)),
      catchError((error: ApiError) => {
        if (error.status !== 401) return throwError(() => error);
        this.clear();
        return of(null);
      }),
    );
  }

  start(user: SessionUser): void {
    this.current.set(user);
  }

  /** The session stays open when the server could not be told to close it. */
  signOut(): Observable<unknown> {
    return this.http.post('/api/auth/logout', null).pipe(tap(() => this.clear()));
  }

  clear(): void {
    this.current.set(null);
  }
}
