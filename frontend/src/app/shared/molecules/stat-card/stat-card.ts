import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Card } from 'primeng/card';
import { Skeleton } from 'primeng/skeleton';

/** A total with a link to the list behind it. A `null` value is still loading. */
@Component({
  selector: 'app-stat-card',
  imports: [Card, RouterLink, Skeleton],
  template: `
    <p-card>
      <h2>{{ label() }}</h2>
      @if (value() === null) {
        <p-skeleton width="4rem" height="2.5rem" />
      } @else {
        <p class="value">{{ value() }}</p>
      }
      <a [routerLink]="link()" [attr.aria-label]="linkLabel()">{{ linkText() }}</a>
    </p-card>
  `,
  styles: `
    h2 {
      margin: 0;
      font-size: 1rem;
      font-weight: 500;
    }

    .value,
    p-skeleton {
      display: block;
      margin: 0.5rem 0;
      font-size: 2rem;
      font-weight: 700;
      line-height: 2.5rem;
    }

    a {
      color: var(--p-primary-color);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatCard {
  readonly label = input.required<string>();
  readonly value = input.required<number | null>();
  readonly link = input.required<string>();
  readonly linkText = input.required<string>();
  /** What a screen reader says for the link, which on its own does not tell where it goes. */
  readonly linkLabel = input.required<string>();
}
