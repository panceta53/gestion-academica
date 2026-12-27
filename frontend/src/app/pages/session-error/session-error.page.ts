import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { Router } from '@angular/router';

import { PATHS } from '../../core/constants/paths';
import { TEXTS } from '../../core/constants/texts';
import { AuthLayout } from '../../shared/templates/auth-layout/auth-layout';

/** Shown when the session could not be checked, which is not the same as being signed out. */
@Component({
  selector: 'app-session-error-page',
  imports: [AuthLayout],
  template: `
    <app-auth-layout>
      <p>{{ texts.sessionCheckFailed }}</p>
      <button type="button" (click)="retry()">{{ texts.retry }}</button>
    </app-auth-layout>
  `,
  // A native button: PrimeNG's would add some 60 kB to the initial bundle.
  styles: `
    button {
      min-height: 2.75rem;
      padding: 0 1.5rem;
      border: 0;
      border-radius: var(--p-content-border-radius);
      background: var(--p-primary-color);
      color: var(--p-primary-contrast-color);
      font: inherit;
      cursor: pointer;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SessionErrorPage {
  private readonly router = inject(Router);

  readonly returnUrl = input<string>();

  protected readonly texts = TEXTS;

  protected retry(): void {
    void this.router.navigateByUrl(this.returnUrl() ?? PATHS.dashboard, { replaceUrl: true });
  }
}
