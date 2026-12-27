import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'primeng/button';
import { Select } from 'primeng/select';

import { TEXTS } from '../../../core/constants/texts';
import { TableFilter } from '../../../core/table/table.models';

/** The selectors of a list and the button that clears them together with the search. */
@Component({
  selector: 'app-filter-bar',
  imports: [Button, FormsModule, Select],
  template: `
    @for (filter of choices(); track filter.key) {
      <p-select
        [options]="filter.options"
        optionLabel="label"
        optionValue="value"
        [ngModel]="values()[filter.key] || ''"
        [ariaLabel]="filter.label"
        (onChange)="select(filter.key, $event.value)"
      />
    }
    <p-button
      severity="secondary"
      [outlined]="true"
      [label]="texts.table.clearFilters"
      (onClick)="clear.emit()"
    />
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilterBar {
  readonly filters = input<readonly TableFilter[]>([]);
  readonly values = input<Record<string, string>>({});
  readonly filtersChange = output<Record<string, string>>();
  readonly clear = output<void>();

  protected readonly texts = TEXTS;

  /** Values travel as text, as they are read back from the URL. */
  protected readonly choices = computed(() =>
    this.filters().map(({ key, label, options }) => ({
      key,
      label,
      options: [
        { label: `${label}: ${TEXTS.table.all}`, value: '' },
        ...options.map((option) => ({ label: option.label, value: String(option.value) })),
      ],
    })),
  );

  protected select(key: string, value: string): void {
    const rest = Object.entries(this.values()).filter(([name]) => name !== key);
    this.filtersChange.emit(Object.fromEntries(value ? [...rest, [key, value]] : rest));
  }
}
