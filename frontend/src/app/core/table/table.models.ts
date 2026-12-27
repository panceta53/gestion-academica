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
}

export interface TableFilter {
  key: string;
  label: string;
  options: readonly { label: string; value: string | number }[];
}

export interface TableAction {
  id: string;
  label: string;
  icon: string;
}

export interface TableConfig<T> {
  columns: readonly TableColumn<T>[];
  /** Field that names a row: the card title on small screens. */
  titleKey: keyof T & string;
  searchLabel: string;
  emptyMessage: string;
  filters?: readonly TableFilter[];
  actions?: readonly TableAction[];
}

export interface TableActionEvent<T> {
  id: string;
  row: T;
}
