import { HttpClient } from '@angular/common/http';
import { computed, effect, inject, linkedSignal, untracked } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Params, Router } from '@angular/router';

import { TEXTS } from '../constants/texts';
import { ApiError } from '../http/api-error';

import { PagedResult, TableConfig, TableQuery, TableRow } from './table.models';
import { parseTableQuery, toApiParams, toUrlParams } from './table-query';

const serialize = (params: Params) =>
  JSON.stringify(
    Object.keys(params)
      .sort()
      .map((key) => [key, String(params[key])]),
  );

/**
 * A server-side list whose query lives in the URL. Call it from the page's field initialisers.
 * A newer query cancels the request in flight, so a late response cannot replace it.
 */
export function injectPagedList<T extends TableRow>(url: string, config: TableConfig<T>) {
  const http = inject(HttpClient);
  const route = inject(ActivatedRoute);
  const router = inject(Router);

  const params = toSignal(route.queryParams, { initialValue: route.snapshot.queryParams });
  const query = computed(() => parseTableQuery(params(), config), {
    equal: (a, b) => serialize(toApiParams(a)) === serialize(toApiParams(b)),
  });
  const resource = rxResource({
    params: () => query(),
    stream: ({ params }) => http.get<PagedResult<T>>(url, { params: toApiParams(params) }),
  });
  const loaded = computed(() => (resource.hasValue() ? resource.value() : undefined));
  // The last page stays on screen while the next one loads.
  const page = linkedSignal<PagedResult<T> | undefined, PagedResult<T> | undefined>({
    source: loaded,
    computation: (current, previous) => current ?? previous?.value,
  });

  const setQuery = (next: TableQuery, replaceUrl = false) =>
    void router.navigate([], { relativeTo: route, queryParams: toUrlParams(next), replaceUrl });

  effect(() => {
    if (serialize(params()) !== serialize(toUrlParams(query()))) {
      untracked(() => setQuery(query(), true));
    }
  });

  // Deleting the only record of the last page leaves that page empty.
  effect(() => {
    const result = loaded();
    if (!result || result.items.length) return;
    untracked(() => {
      const { pagina } = query();
      if (pagina > 1) {
        setQuery(
          { ...query(), pagina: Math.max(1, Math.min(result.totalPaginas, pagina - 1)) },
          true,
        );
      }
    });
  });

  /**
   * Searches from the first page, so that a record the user has just written is on screen.
   * `defaultOrder` also drops the sort, for lists where many records match the same search.
   */
  const show = (busqueda: string, { defaultOrder = false } = {}) => {
    const next = {
      ...query(),
      ...(defaultOrder ? { ordenarPor: null, direccion: null } : {}),
      busqueda,
      filtros: {},
      pagina: 1,
    };
    // Navigating to the current query changes nothing, and the list still has to be read again.
    if (serialize(toApiParams(next)) === serialize(toApiParams(query()))) resource.reload();
    else setQuery(next);
  };

  return {
    page: page.asReadonly(),
    query,
    loading: resource.isLoading,
    failed: computed(() => !!resource.error()),
    // Not being allowed is not something that trying again solves, so the reason is shown.
    errorMessage: computed(() => {
      const error = resource.error() as (Partial<ApiError> & { cause?: ApiError }) | undefined;
      const { status, message } = error?.cause ?? error ?? {};
      return status === 403 && message ? message : TEXTS.errors.unexpected;
    }),
    setQuery,
    show,
    reload: () => void resource.reload(),
  };
}
