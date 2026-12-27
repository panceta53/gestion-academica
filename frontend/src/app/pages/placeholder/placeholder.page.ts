import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Stands in for a page until its own story is built. */
@Component({
  selector: 'app-placeholder-page',
  template: '<h1>{{ heading() }}</h1>',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlaceholderPage {
  readonly heading = input.required<string>();
}
