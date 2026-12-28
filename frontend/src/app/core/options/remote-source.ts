import { HttpClient } from '@angular/common/http';
import { inject, linkedSignal, Signal, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  catchError,
  EMPTY,
  exhaustMap,
  filter,
  map,
  of,
  startWith,
  Subject,
  switchMap,
} from 'rxjs';

import { PagedResult } from '../table/table.models';

/** How many choices a remote selector asks for at a time; the API takes 10, 25 or 50. */
const OPTIONS_PER_PAGE = 25;

export interface SelectOption {
  label: string;
  value: string | number;
}

/** Choices searched on the server while the user types. Presentational pieces only see this. */
export interface RemoteSource {
  /** A new array for each answer. */
  options: Signal<readonly SelectOption[]>;
  /** Starts again from the first page. */
  search(text: string): void;
  /** Appends the next page; does nothing while one is on its way or when there are no more. */
  loadMore(): void;
}

interface Named {
  id: number;
  nombre: string;
}

const toOption = ({ id, nombre }: Named): SelectOption => ({ value: id, label: nombre });

/**
 * Choices from a list of records kept by name. Call it from the page's field initialisers.
 * `filters` narrow the list in every request.
 */
export function injectRemoteSource(
  url: string,
  filters: Record<string, string | boolean> = {},
): RemoteSource {
  const http = inject(HttpClient);
  const searches = new Subject<string>();
  const scrolls = new Subject<void>();
  const options = signal<readonly SelectOption[]>([]);

  const pagesOf = (text: string) => {
    let loaded: SelectOption[] = [];
    let page = 1;
    let complete = false;

    return scrolls.pipe(
      startWith(undefined),
      filter(() => !complete),
      // A page is asked once: scrolling on while it travels is ignored.
      exhaustMap(() =>
        http
          .get<PagedResult<Named>>(url, {
            params: {
              ...filters,
              pagina: page,
              tamanioPagina: OPTIONS_PER_PAGE,
              ...(text ? { busqueda: text } : {}),
            },
          })
          .pipe(
            map(({ items, totalRegistros }) => {
              loaded = [...loaded, ...items.map(toOption)];
              complete = !items.length || loaded.length >= totalRegistros;
              page++;
              return loaded;
            }),
            // The interceptor announces the failure. A later page is asked again on the next scroll.
            catchError(() => (page === 1 ? of<SelectOption[]>([]) : EMPTY)),
          ),
      ),
    );
  };

  // A new search cancels whatever the previous one was still waiting for.
  searches
    .pipe(switchMap(pagesOf), takeUntilDestroyed())
    .subscribe((loaded) => options.set(loaded));

  return {
    options: options.asReadonly(),
    search: (text) => searches.next(text),
    loadMore: () => scrolls.next(),
  };
}

/** The choice with the given id, to show its name when only the id is known. */
export function injectSelectedOption(
  url: string,
  id: Signal<string | undefined>,
): Signal<SelectOption | null> {
  const http = inject(HttpClient);
  const resource = rxResource({
    params: () => id(),
    stream: ({ params }) => http.get<Named>(`${url}/${params}`).pipe(map(toOption)),
  });

  return linkedSignal<
    { id: string | undefined; loaded: SelectOption | undefined },
    SelectOption | null
  >({
    source: () => ({ id: id(), loaded: resource.hasValue() ? resource.value() : undefined }),
    // The previous name stays until the new one arrives.
    computation: ({ id, loaded }, previous) =>
      id ? (String(loaded?.value) === id ? loaded! : (previous?.value ?? null)) : null,
  }).asReadonly();
}
