import { ChangeDetectionStrategy, Component } from '@angular/core';

import { TEXTS } from '../../../core/constants/texts';

@Component({
  selector: 'app-auth-layout',
  template: `
    <main class="card">
      <h1>{{ texts.appName }}</h1>
      <ng-content />
    </main>
  `,
  styles: `
    :host {
      display: grid;
      place-items: center;
      min-height: 100vh;
      padding: 1rem;
    }

    .card {
      width: min(100%, 24rem);
      padding: 2rem 1.5rem;
      background: var(--p-content-background);
      border: 1px solid var(--p-content-border-color);
      border-radius: var(--p-content-border-radius);
      text-align: center;
    }

    h1 {
      margin-top: 0;
      color: var(--p-primary-color);
      font-size: 1.5rem;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthLayout {
  protected readonly texts = TEXTS;
}
