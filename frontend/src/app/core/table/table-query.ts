import { Params } from '@angular/router';

import { isReversed, readBound } from '../format/decimal';

import {
  DecimalRange,
  PAGE_SIZES,
  SEARCH_MAX_LENGTH,
  TableConfig,
  TableFilter,
  TableQuery,
  TableRow,
} from './table.models';

const DEFAULT_PAGE_SIZE = PAGE_SIZES[0];

const single = (value: unknown): string => (typeof value === 'string' ? value : '');

function readRange(params: Params, key: string, { to, highest }: DecimalRange): [string, string][] {
  const from = readBound(single(params[key]), highest) ?? '';
  const until = readBound(single(params[to.key]), highest) ?? '';
  // There is no telling which end of a reversed range is the wrong one.
  return isReversed(from, until)
    ? []
    : [
        [key, from],
        [to.key, until],
      ];
}

function readFilters(params: Params, filters: readonly TableFilter[]): Record<string, string> {
  const entries = filters.flatMap(({ key, remote, range }): [string, string][] => {
    if (range) return readRange(params, key, range);
    const value = single(params[key]);
    // The value of a remote filter is a record id.
    return [[key, remote && !/^\d+$/.test(value) ? '' : value]];
  });
  return Object.fromEntries(entries.filter(([, value]) => value));
}

/** Reads the query from the URL. Anything invalid falls back to its default. */
export function parseTableQuery<T extends TableRow>(
  params: Params,
  config: TableConfig<T>,
): TableQuery {
  const pagina = Number(params['pagina']);
  const tamanioPagina = Number(params['tamanioPagina']);
  const ordenarPor = single(params['ordenarPor']);
  const direccion = single(params['direccion']);
  const sorted =
    config.columns.some(
      (column) => column.sortable && (column.sortKey ?? column.key) === ordenarPor,
    ) &&
    (direccion === 'asc' || direccion === 'desc');

  return {
    pagina: Number.isInteger(pagina) && pagina > 0 ? pagina : 1,
    tamanioPagina: PAGE_SIZES.includes(tamanioPagina) ? tamanioPagina : DEFAULT_PAGE_SIZE,
    ordenarPor: sorted ? ordenarPor : null,
    direccion: sorted ? direccion : null,
    busqueda: single(params['busqueda']).trim().slice(0, SEARCH_MAX_LENGTH),
    filtros: readFilters(params, config.filters ?? []),
  };
}

/** Parameters of the request: the page is always explicit, empty values are left out. */
export function toApiParams(query: TableQuery): Record<string, string | number> {
  const { pagina, tamanioPagina, ordenarPor, direccion, busqueda, filtros } = query;

  return {
    pagina,
    tamanioPagina,
    ...(ordenarPor && direccion ? { ordenarPor, direccion } : {}),
    ...(busqueda ? { busqueda } : {}),
    ...filtros,
  };
}

/** Parameters of the address bar, which also leaves the defaults out. */
export function toUrlParams(query: TableQuery): Params {
  const params: Params = toApiParams(query);
  if (query.pagina === 1) delete params['pagina'];
  if (query.tamanioPagina === DEFAULT_PAGE_SIZE) delete params['tamanioPagina'];
  return params;
}
