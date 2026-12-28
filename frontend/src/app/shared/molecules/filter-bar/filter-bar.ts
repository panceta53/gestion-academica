import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  output,
  viewChildren,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Button } from 'primeng/button';
import { Select } from 'primeng/select';

import { TEXTS } from '../../../core/constants/texts';
import { SelectOption } from '../../../core/options/remote-source';
import { TableFilter } from '../../../core/table/table.models';
import { RangeFilter } from '../range-filter/range-filter';
import { RemoteSelect } from '../remote-select/remote-select';

/** The filters of a list and the button that clears them together with the search. */
@Component({
  selector: 'app-filter-bar',
  imports: [Button, FormsModule, RangeFilter, RemoteSelect, Select],
  template: `
    @for (filter of choices(); track filter.key) {
      @if (filter.range; as range) {
        <app-range-filter
          [label]="filter.label"
          [range]="range"
          [from]="values()[filter.key] || ''"
          [to]="values()[range.to.key] || ''"
          (rangeChange)="bounded(filter.key, range.to.key, $event)"
        />
      } @else if (filter.remote; as remote) {
        <app-remote-select
          [source]="remote.source"
          [ngModel]="remote.selected()"
          [ariaLabel]="filter.label"
          [placeholder]="filter.label + ': ' + texts.table.all"
          [keepChoice]="true"
          (chosen)="choose(filter.key, $event)"
        />
      } @else {
        <p-select
          [options]="filter.options"
          optionLabel="label"
          optionValue="value"
          [ngModel]="values()[filter.key] || ''"
          [ariaLabel]="filter.label"
          (onChange)="select(filter.key, $event.value)"
        />
      }
    }
    <p-button
      severity="secondary"
      [outlined]="true"
      [label]="texts.table.clearFilters"
      (onClick)="clearAll()"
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

  private readonly ranges = viewChildren(RangeFilter);

  /** Values travel as text, as they are read back from the URL. */
  protected readonly choices = computed(() =>
    this.filters()
      .filter((filter) => !filter.hidden)
      .map(({ key, label, remote, range, options = [] }) => ({
        key,
        label,
        remote,
        range,
        options: [
          { label: `${label}: ${TEXTS.table.all}`, value: '' },
          ...options.map((option) => ({ label: option.label, value: String(option.value) })),
        ],
      })),
  );

  protected choose(key: string, option: SelectOption | null): void {
    const value = option ? String(option.value) : '';
    if (value !== (this.values()[key] ?? '')) this.select(key, value);
  }

  protected select(key: string, value: string): void {
    this.change({ [key]: value });
  }

  protected bounded(from: string, to: string, range: { from: string; to: string }): void {
    this.change({ [from]: range.from, [to]: range.to });
  }

  /** An empty value takes its filter away. */
  private change(changes: Record<string, string>): void {
    const rest = Object.entries(this.values()).filter(([name]) => !(name in changes));
    const added = Object.entries(changes).filter(([, value]) => value);
    this.filtersChange.emit(Object.fromEntries([...rest, ...added]));
  }

  protected clearAll(): void {
    // What was typed and never applied is not in the query, so clearing it changes nothing there.
    this.ranges().forEach((range) => range.reset());
    this.clear.emit();
  }
}
