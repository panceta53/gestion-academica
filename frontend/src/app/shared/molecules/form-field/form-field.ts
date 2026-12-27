import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-form-field',
  template: `
    <label [id]="labelId()" [for]="fieldId()">
      {{ label() }}
      @if (required()) {
        <span aria-hidden="true">*</span>
      }
    </label>
    <ng-content />
    @if (hint()) {
      <small class="hint">{{ hint() }}</small>
    }
    @if (error()) {
      <small class="error" role="alert" [id]="fieldId() + '-error'">{{ error() }}</small>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 0.35rem;
      margin-bottom: 1rem;
      text-align: left;
    }

    .error {
      color: var(--p-red-700);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormField {
  readonly fieldId = input.required<string>();
  /** For controls that a `label` element cannot name, which refer to it instead. */
  readonly labelId = input<string>();
  readonly label = input.required<string>();
  readonly error = input<string | null>(null);
  readonly hint = input<string>();
  readonly required = input(false);
}
