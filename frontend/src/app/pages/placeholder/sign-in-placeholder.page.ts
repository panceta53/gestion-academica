import { ChangeDetectionStrategy, Component } from '@angular/core';

import { TEXTS } from '../../core/constants/texts';
import { AuthLayout } from '../../shared/templates/auth-layout/auth-layout';

/** Stands in for the sign-in page of HU-AUT-01, which brings the form. */
@Component({
  selector: 'app-sign-in-placeholder-page',
  imports: [AuthLayout],
  template: `
    <app-auth-layout>
      <h2>{{ texts.signIn }}</h2>
    </app-auth-layout>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignInPlaceholderPage {
  protected readonly texts = TEXTS;
}
