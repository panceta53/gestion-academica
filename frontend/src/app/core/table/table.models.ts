import { Signal } from '@angular/core';

import { RemoteSource, SelectOption } from '../options/remote-source';

export const PAGE_SIZES = [10, 25, 50];

/** Longest search text the API accepts. */
export const SEARCH_MAX_LENGTH = 100;

export type SortDirection = 'asc' | 'desc';

/** What a list asks the server for. */
export interface TableQuery {
  pagina: number;
  tamanioPagina: number;
  ordenarPor: string | null;
  direccion: SortDirection | null;
  busqueda: string;
  filtros: Record<string, string>;
}

/** The paged responses of CONTRATOS.yaml. */
export interface PagedResult<T> {
  items: T[];
  paginaActual: number;
  tamanioPagina: number;
  totalRegistros: number;
  totalPaginas: number;
}

export interface TableRow {
  id: number;
}

export interface TableColumn<T> {
  key: keyof T & string;
  header: string;
  sortable?: boolean;
  /** Name of the column in `ordenarPor`, when it differs from the field. */
  sortKey?: string;
  /**
   * A `grade` is shown as a tag, and beside the title of a card; a `status` is a boolean shown as
   * an "Activo" or "Inactivo" tag.
   */
  type?: 'grade' | 'status';
}

/** Two ends typed by hand, each optional and both included. */
export interface DecimalRange {
  /** The upper end; the lower one is the filter itself. */
  to: { key: string; label: string };
  highest: number;
  invalidMessage: string;
  orderMessage: string;
}

export interface TableFilter {
  key: string;
  label: string;
  /** Fixed choices. */
  options?: readonly SelectOption[];
  /** Choices searched on the server, instead of fixed ones; the value is a record id. */
  remote?: { source: RemoteSource; selected: Signal<SelectOption | null> };
  /** Makes it a range of decimals, typed in two inputs. */
  range?: DecimalRange;
  /** Read from the URL and sent to the server, without a selector. */
  hidden?: boolean;
}

export interface TableAction<T extends TableRow = TableRow> {
  id: string;
  label: string;
  icon: string;
  /** Whether a row offers the action; every row does when omitted. */
  shownFor?(row: T): boolean;
}

export interface TableConfig<T extends TableRow> {
  columns: readonly TableColumn<T>[];
  /** Field that names a row: the card title on small screens. */
  titleKey: keyof T & string;
  /** Field added to the title, for records their name alone does not tell apart. */
  subtitleKey?: keyof T & string;
  searchLabel: string;
  emptyMessage: string;
  filters?: readonly TableFilter[];
  actions?: readonly TableAction<T>[];
}

export interface TableActionEvent<T> {
  id: string;
  row: T;
}
