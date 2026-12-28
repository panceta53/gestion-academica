import { BreakpointObserver } from '@angular/cdk/layout';
import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { PrimeTemplate } from 'primeng/api';
import { Accordion, AccordionContent, AccordionHeader, AccordionPanel } from 'primeng/accordion';
import { Button } from 'primeng/button';
import { Paginator, PaginatorState } from 'primeng/paginator';
import { TableModule } from 'primeng/table';
import { map } from 'rxjs';

import { TEXTS } from '../../../core/constants/texts';
import {
  PAGE_SIZES,
  PagedResult,
  TableAction,
  TableActionEvent,
  TableColumn,
  TableConfig,
  TableQuery,
  TableRow,
} from '../../../core/table/table.models';
import { GradeTag } from '../../atoms/grade-tag/grade-tag';
import { StatusTag } from '../../atoms/status-tag/status-tag';
import { FilterBar } from '../../molecules/filter-bar/filter-bar';
import { SearchInput } from '../../molecules/search-input/search-input';

const SMALL_SCREEN = '(max-width: 767.98px)';
/** Where the elements that belong to one record live, as a table row or as a card. */
const RECORD = 'tbody tr, p-accordion-panel';

/** A server-side list: it never pages or sorts in memory, it reports the query it wants. */
@Component({
  selector: 'app-data-table',
  imports: [
    Accordion,
    AccordionContent,
    AccordionHeader,
    AccordionPanel,
    Button,
    FilterBar,
    GradeTag,
    Paginator,
    PrimeTemplate,
    SearchInput,
    StatusTag,
    TableModule,
  ],
  templateUrl: './data-table.html',
  styleUrl: './data-table.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(focusin)': 'focused($event.target)' },
})
export class DataTable<T extends TableRow> {
  readonly config = input.required<TableConfig<T>>();
  readonly page = input<PagedResult<T>>();
  readonly query = input.required<TableQuery>();
  readonly loading = input(false);
  readonly error = input(false);
  readonly errorMessage = input<string>(TEXTS.errors.unexpected);
  readonly queryChange = output<TableQuery>();
  readonly action = output<TableActionEvent<T>>();
  readonly retry = output<void>();

  protected readonly texts = TEXTS;
  protected readonly pageSizes = PAGE_SIZES;
  private readonly searchBox = viewChild.required(SearchInput);
  /** The last element of a record that had the focus, until the focus moves on within the list. */
  private recordFocus: HTMLElement | null = null;

  protected readonly compact = toSignal(
    inject(BreakpointObserver)
      .observe(SMALL_SCREEN)
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  /** Columns a card shows below its title. */
  protected readonly details = computed(() => {
    const { columns, titleKey, subtitleKey } = this.config();
    return columns.filter(
      ({ key, type }) => key !== titleKey && key !== subtitleKey && type !== 'grade',
    );
  });

  /** A card with nothing to show inside is not worth opening. */
  protected readonly expandable = computed(
    () => !!(this.details().length || this.config().actions?.length),
  );

  /** Grades a card shows beside its title. */
  protected readonly grades = computed(() =>
    this.config().columns.filter((column) => column.type === 'grade'),
  );

  protected readonly emptyMessage = computed(() => {
    const { busqueda, filtros } = this.query();
    return busqueda || Object.keys(filtros).length
      ? TEXTS.table.noMatches
      : this.config().emptyMessage;
  });

  constructor() {
    // New data can remove or move the row that had the focus, which leaves it nowhere.
    afterRenderEffect(() => {
      this.page();
      this.error();
      this.compact();
      this.recoverFocus();
    });
  }

  /** Rows keep their elements, and with them the focus, when their record is read again. */
  protected readonly trackRow = (_: number, row: T) => row.id;

  protected focused(target: EventTarget | null): void {
    const element = target as HTMLElement;
    this.recordFocus = element.closest(RECORD) ? element : null;
  }

  private recoverFocus(): void {
    const element = this.recordFocus;
    if (!element) return;
    const active = document.activeElement;
    // A confirmation closing over a removed row still holds the focus for a moment.
    const lost = !active || active === document.body || !!active.closest('[role="alertdialog"]');

    if (!element.isConnected) {
      this.recordFocus = null;
      if (lost) this.searchBox().focus();
    } else if (active === document.body) {
      element.focus();
    }
  }

  protected actionsFor(row: T): TableAction<T>[] {
    return (this.config().actions ?? []).filter((action) => action.shownFor?.(row) ?? true);
  }

  protected active(row: T, column: TableColumn<T>): boolean {
    return !!row[column.key];
  }

  protected cell(row: T, column: TableColumn<T>): string {
    return String(row[column.key] ?? TEXTS.table.emptyValue);
  }

  protected title(row: T): string {
    const { titleKey, subtitleKey } = this.config();
    return [titleKey, ...(subtitleKey ? [subtitleKey] : [])].map((key) => row[key]).join(' · ');
  }

  protected grade(row: T, column: TableColumn<T>): number {
    return Number(row[column.key]);
  }

  private sortKey(column: TableColumn<T>): string {
    return column.sortKey ?? column.key;
  }

  protected ariaSort(column: TableColumn<T>): string | null {
    if (!column.sortable) return null;
    const { ordenarPor, direccion } = this.query();
    if (ordenarPor !== this.sortKey(column)) return 'none';
    return direccion === 'asc' ? 'ascending' : 'descending';
  }

  protected sortBy(column: TableColumn<T>): void {
    const ascending = this.ariaSort(column) === 'ascending';
    this.change({ ordenarPor: this.sortKey(column), direccion: ascending ? 'desc' : 'asc' });
  }

  protected paginate({ first = 0, rows }: PaginatorState): void {
    const { pagina, tamanioPagina } = this.query();
    const size = rows ?? tamanioPagina;
    if (size !== tamanioPagina) {
      this.change({ tamanioPagina: size, pagina: 1 });
    } else if (first / size + 1 !== pagina) {
      this.change({ pagina: first / size + 1 });
    }
  }

  protected searched(busqueda: string): void {
    this.change({ busqueda, pagina: 1 });
  }

  protected filtered(filtros: Record<string, string>): void {
    this.change({ filtros, pagina: 1 });
  }

  protected clearFilters(): void {
    this.change({ busqueda: '', filtros: {}, pagina: 1 });
  }

  private change(changes: Partial<TableQuery>): void {
    this.queryChange.emit({ ...this.query(), ...changes });
  }
}
