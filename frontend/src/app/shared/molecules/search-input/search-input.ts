import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';
import { InputText } from 'primeng/inputtext';

import { SEARCH_MAX_LENGTH } from '../../../core/table/table.models';

const DEBOUNCE_MS = 300;

@Component({
  selector: 'app-search-input',
  imports: [InputText],
  template: `
    <input
      #field
      pInputText
      type="search"
      [attr.aria-label]="label()"
      [placeholder]="label()"
      [maxLength]="maxLength"
      (input)="typed(field.value)"
    />
  `,
  styles: `
    input {
      width: 100%;
      min-height: 2.75rem;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchInput {
  readonly label = input.required<string>();
  readonly value = input('');
  // Not `search`: the browser fires a DOM event of that name on a search field, which bubbles to
  // the host and would reach the same listener with an `Event` instead of the text.
  readonly searchChange = output<string>();

  protected readonly maxLength = SEARCH_MAX_LENGTH;
  private readonly field = viewChild.required<ElementRef<HTMLInputElement>>('field');
  private timer?: ReturnType<typeof setTimeout>;
  /** What was last reported, so that its echo does not overwrite what is being typed. */
  private reported = '';

  constructor() {
    effect(() => {
      const value = this.value();
      if (value === this.reported) return;
      clearTimeout(this.timer);
      this.reported = value;
      this.field().nativeElement.value = value;
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  focus(): void {
    this.field().nativeElement.focus();
  }

  protected typed(text: string): void {
    clearTimeout(this.timer);
    this.timer = setTimeout(() => {
      const value = text.trim();
      if (value === this.reported) return;
      this.reported = value;
      this.searchChange.emit(value);
    }, DEBOUNCE_MS);
  }
}
