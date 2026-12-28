import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { InputText } from 'primeng/inputtext';

import { isReversed, readBound, withPoint } from '../../../core/format/decimal';
import { DecimalRange } from '../../../core/table/table.models';

const DEBOUNCE_MS = 300;

let instances = 0;

interface Bounds {
  from: string;
  to: string;
}

interface RangeError {
  from: boolean;
  to: boolean;
  message: string;
}

/** The two ends of a range of decimals. It only reports a range that can be asked for. */
@Component({
  selector: 'app-range-filter',
  imports: [InputText],
  template: `
    <div class="bounds">
      <input
        #lower
        pInputText
        type="text"
        inputmode="decimal"
        autocomplete="off"
        [attr.aria-label]="label()"
        [placeholder]="label()"
        [attr.aria-invalid]="!!error()?.from"
        [attr.aria-describedby]="error() ? errorId : null"
        (input)="typed(lower)"
      />
      <input
        #upper
        pInputText
        type="text"
        inputmode="decimal"
        autocomplete="off"
        [attr.aria-label]="range().to.label"
        [placeholder]="range().to.label"
        [attr.aria-invalid]="!!error()?.to"
        [attr.aria-describedby]="error() ? errorId : null"
        (input)="typed(upper)"
      />
    </div>
    @if (error(); as error) {
      <small class="error" role="alert" [id]="errorId">{{ error.message }}</small>
    }
  `,
  styles: `
    :host {
      display: block;
      flex: 1 1 16rem;
      min-width: 0;
    }

    .bounds {
      display: flex;
      gap: 0.5rem;
    }

    input {
      flex: 1 1 0;
      width: 100%;
      min-width: 0;
      min-height: 2.75rem;
    }

    .error {
      display: block;
      margin-top: 0.25rem;
      color: var(--p-red-700);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RangeFilter {
  /** Name of the lower end. */
  readonly label = input.required<string>();
  readonly range = input.required<DecimalRange>();
  readonly from = input('');
  readonly to = input('');
  readonly rangeChange = output<Bounds>();

  protected readonly error = signal<RangeError | null>(null);
  protected readonly errorId = `range-filter-${++instances}-error`;

  private readonly lower = viewChild.required<ElementRef<HTMLInputElement>>('lower');
  private readonly upper = viewChild.required<ElementRef<HTMLInputElement>>('upper');
  private timer?: ReturnType<typeof setTimeout>;
  /** What was last reported, so that its echo does not overwrite what is being typed. */
  private reported: Bounds = { from: '', to: '' };

  constructor() {
    effect(() => {
      const from = this.from();
      const to = this.to();
      if (from !== this.reported.from || to !== this.reported.to) this.show(from, to);
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  /** Empties both inputs, along with whatever was not reported yet. */
  reset(): void {
    this.show('', '');
  }

  protected typed(field: HTMLInputElement): void {
    const text = withPoint(field.value);
    if (text !== field.value) {
      // Writing the value would otherwise move the caret to the end.
      const { selectionStart, selectionEnd } = field;
      field.value = text;
      field.setSelectionRange(selectionStart, selectionEnd);
    }
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.report(), DEBOUNCE_MS);
  }

  private show(from: string, to: string): void {
    clearTimeout(this.timer);
    this.reported = { from, to };
    this.lower().nativeElement.value = from;
    this.upper().nativeElement.value = to;
    this.error.set(null);
  }

  private report(): void {
    const { highest, invalidMessage, orderMessage } = this.range();
    const from = readBound(this.lower().nativeElement.value, highest);
    const to = readBound(this.upper().nativeElement.value, highest);

    if (from === null || to === null) {
      this.error.set({ from: from === null, to: to === null, message: invalidMessage });
    } else if (isReversed(from, to)) {
      this.error.set({ from: true, to: true, message: orderMessage });
    } else {
      this.error.set(null);
      if (from === this.reported.from && to === this.reported.to) return;
      this.reported = { from, to };
      this.rangeChange.emit(this.reported);
    }
  }
}
