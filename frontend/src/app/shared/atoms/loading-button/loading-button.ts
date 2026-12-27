import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Button } from 'primeng/button';

/** Blocked while its request is in flight, so that nothing is sent twice. */
@Component({
  selector: 'app-loading-button',
  imports: [Button],
  template: `
    <p-button
      [type]="type()"
      [label]="label()"
      [loading]="loading()"
      [disabled]="loading()"
      [fluid]="fluid()"
      (onClick)="pressed.emit()"
    />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoadingButton {
  readonly label = input.required<string>();
  readonly loading = input(false);
  readonly type = input<'button' | 'submit'>('button');
  readonly fluid = input(false);
  readonly pressed = output<void>();
}
