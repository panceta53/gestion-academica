import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';
import { AutoComplete, AutoCompleteCompleteEvent } from 'primeng/autocomplete';
import { ScrollerLazyLoadEvent } from 'primeng/scroller';

import { RemoteSource, SelectOption } from '../../../core/options/remote-source';
import { SEARCH_MAX_LENGTH } from '../../../core/table/table.models';
import { TEXTS } from '../../../core/constants/texts';

// PrimeNG takes the `value` of a suggestion as the picked value, so the option travels wrapped.
interface Choice {
  label: string;
  option: SelectOption;
}

type Shown = Choice | string | null;

/** Height of an option, which the virtual scroller needs to know; also a comfortable touch target. */
const OPTION_HEIGHT = 44;
/** How close to the last loaded choice the list has to get for the next page to be asked. */
const LOAD_AHEAD = 5;

const toChoice = (option: SelectOption): Choice => ({ label: option.label, option });

/**
 * A selector whose choices are searched on the server. Its value is the picked option: text that
 * was typed without picking one counts as empty.
 */
@Component({
  selector: 'app-remote-select',
  imports: [AutoComplete, FormsModule],
  template: `
    <p-autocomplete
      [ngModel]="shown()"
      (ngModelChange)="typed($event)"
      [suggestions]="choices()"
      (completeMethod)="search($event)"
      [virtualScroll]="true"
      [virtualScrollItemSize]="optionHeight"
      [lazy]="true"
      (onLazyLoad)="scrolled($event)"
      (onBlur)="blurred()"
      optionLabel="label"
      [dropdown]="true"
      [dropdownAriaLabel]="texts.options.show"
      [inputId]="inputId()"
      [placeholder]="placeholder()"
      [ariaLabel]="ariaLabel()"
      [ariaLabelledBy]="ariaLabelledBy()"
      [invalid]="invalid()"
      [maxlength]="maxLength"
      [emptyMessage]="emptyMessage()"
      [fluid]="true"
      appendTo="body"
      panelStyleClass="remote-select-panel"
    />
  `,
  styles: `
    :host {
      display: block;
    }

    /*
     * The virtual scroller positions the choices absolutely, so they cannot widen the panel: it gets
     * a width of its own, at least the one of the field and never wider than the screen.
     */
    ::ng-deep .remote-select-panel {
      width: max(100%, 30rem);
      max-width: calc(100vw - 2.5rem);
    }

    /* A long name takes more lines of the fixed height of an option instead of being cut. */
    ::ng-deep .remote-select-panel .p-autocomplete-option {
      white-space: normal;
      overflow-wrap: anywhere;
      font-size: 0.8125rem;
      line-height: 1.1;
      padding-block: 0;
    }
  `,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: RemoteSelect, multi: true }],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RemoteSelect implements ControlValueAccessor {
  readonly source = input.required<RemoteSource>();
  readonly inputId = input<string>();
  readonly placeholder = input<string>();
  readonly ariaLabel = input<string>();
  readonly ariaLabelledBy = input<string>();
  readonly invalid = input(false);
  /** Said when the server answers no choices. */
  readonly emptyMessage = input<string>(TEXTS.options.none);
  /** Puts the picked option back when the field is left with something else written in it. */
  readonly keepChoice = input(false);
  /** An option was picked, or the field was emptied. */
  readonly chosen = output<SelectOption | null>();

  protected readonly texts = TEXTS;
  protected readonly optionHeight = OPTION_HEIGHT;
  private readonly list = viewChild.required(AutoComplete);
  protected readonly maxLength = SEARCH_MAX_LENGTH;
  protected readonly shown = signal<Shown>(null);
  protected readonly choices = computed(() => this.source().options().map(toChoice));
  private choice: Choice | null = null;
  private onChange: (value: SelectOption | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  writeValue(value: SelectOption | null): void {
    this.choice = value ? toChoice(value) : null;
    this.shown.set(this.choice);
  }

  registerOnChange(onChange: (value: SelectOption | null) => void): void {
    this.onChange = onChange;
  }

  registerOnTouched(onTouched: () => void): void {
    this.onTouched = onTouched;
  }

  protected search({ query }: AutoCompleteCompleteEvent): void {
    // The new results start at the top, wherever the previous ones had been scrolled to.
    this.list().scroller?.scrollToIndex(0);
    this.source().search(query.trim());
  }

  protected scrolled({ last }: ScrollerLazyLoadEvent): void {
    // An empty list reports itself too: asking then would repeat a first page that just failed.
    const count = this.choices().length;
    if (count && last >= count - LOAD_AHEAD) this.source().loadMore();
  }

  protected typed(value: Shown): void {
    this.shown.set(value);
    const choice = value && typeof value === 'object' ? value : null;
    const option = choice?.option ?? null;
    this.onChange(option);
    if (option || !value) {
      this.choice = choice;
      this.chosen.emit(option);
    }
  }

  protected blurred(): void {
    this.onTouched();
    if (this.keepChoice() && typeof this.shown() === 'string') this.shown.set(this.choice);
  }
}
