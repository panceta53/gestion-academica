import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { Message } from 'primeng/message';
import { catchError, map, of, tap } from 'rxjs';

import { SessionUser } from '../../core/auth/session.models';
import { SessionService } from '../../core/auth/session.service';
import { PATHS } from '../../core/constants/paths';
import { ApiError } from '../../core/http/api-error';
import { isAnnounced } from '../../core/http/error.interceptor';
import { LoadingButton } from '../../shared/atoms/loading-button/loading-button';
import { DynamicForm } from '../../shared/organisms/dynamic-form/dynamic-form';
import { FormValue } from '../../shared/organisms/dynamic-form/form-config';
import { AuthLayout } from '../../shared/templates/auth-layout/auth-layout';
import { LOGIN_FORM, LOGIN_TEXTS } from './login.constants';

/** `Sesion` in CONTRATOS.yaml. */
interface Session {
  expiraEn: string;
  usuario: SessionUser;
}

@Component({
  selector: 'app-login-page',
  imports: [AuthLayout, DynamicForm, LoadingButton, Message],
  template: `
    <app-auth-layout>
      <app-dynamic-form [config]="form" [serverErrors]="fieldErrors()" (submitted)="signIn($event)">
        @if (errorMessage(); as message) {
          <p-message severity="error" styleClass="error" role="alert">{{ message }}</p-message>
        }
        <app-loading-button
          type="submit"
          [label]="texts.submit"
          [loading]="loginResource.isLoading()"
          [fluid]="true"
        />
      </app-dynamic-form>
    </app-auth-layout>
  `,
  styles: `
    p-message {
      display: block;
      margin-bottom: 1rem;
      text-align: left;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginPage {
  private readonly http = inject(HttpClient);
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly messages = inject(MessageService);

  protected readonly form = LOGIN_FORM;
  protected readonly texts = LOGIN_TEXTS;

  private readonly credentials = signal<FormValue | undefined>(undefined);

  /** Its value is the failure of the last attempt, or `null` after a successful one. */
  protected readonly loginResource = rxResource({
    params: () => this.credentials(),
    stream: ({ params }) =>
      this.http.post<Session>('/api/auth/login', params).pipe(
        tap(({ usuario }) => this.enter(usuario)),
        map(() => null),
        catchError((error: ApiError) => of(error)),
      ),
  });

  protected readonly fieldErrors = computed(() => this.loginResource.value()?.fieldErrors ?? {});

  protected readonly errorMessage = computed(() => {
    const error = this.loginResource.value();
    // What the interceptor announces and what belongs under a field is not repeated here.
    if (!error || isAnnounced(error.status) || Object.keys(error.fieldErrors).length) return null;
    // A 401 here is not an expired session.
    return error.status === 401 ? LOGIN_TEXTS.badCredentials : error.message;
  });

  protected signIn(credentials: FormValue): void {
    if (!this.loginResource.isLoading()) this.credentials.set(credentials);
  }

  private enter(user: SessionUser): void {
    this.session.start(user);
    // The expired session notice is sticky and no longer applies.
    this.messages.clear();
    void this.router.navigateByUrl(PATHS.dashboard);
  }
}
