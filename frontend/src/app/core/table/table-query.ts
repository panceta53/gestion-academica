import { Params } from '@angular/router';

import { PAGE_SIZES, SEARCH_MAX_LENGTH, TableConfig, TableQuery } from './table.models';

const DEFAULT_PAGE_SIZE = PAGE_SIZES[0];

const single = (value: unknown): string => (typeof value === 'string' ? value : '');

/** Reads the query from the URL. Anything invalid falls back to its default. */
export function parseTableQuery<T>(params: Params, config: TableConfig<T>): TableQuery {
  const pagina = Number(params['pagina']);
  const tamanioPagina = Number(params['tamanioPagina']);
  const ordenarPor = single(params['ordenarPor']);
  const direccion = single(params['direccion']);
  const sorted =
    config.columns.some((column) => column.sortable && column.key === ordenarPor) &&
    (direccion === 'asc' || direccion === 'desc');

  return {
    pagina: Number.isInteger(pagina) && pagina > 0 ? pagina : 1,
    tamanioPagina: PAGE_SIZES.includes(tamanioPagina) ? tamanioPagina : DEFAULT_PAGE_SIZE,
    ordenarPor: sorted ? ordenarPor : null,
    direccion: sorted ? direccion : null,
    busqueda: single(params['busqueda']).trim().slice(0, SEARCH_MAX_LENGTH),
    filtros: Object.fromEntries(
      (config.filters ?? [])
        .map(({ key }) => [key, single(params[key])])
        .filter(([, value]) => value),
    ),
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
