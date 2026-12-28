import { HttpTestingController } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Paginator } from 'primeng/paginator';

import { AppHarness, buttonNamed, startApp, typeInto } from '../../../../testing';
import { injectPagedList } from '../../../core/table/paged-list';
import { TableActionEvent, TableConfig } from '../../../core/table/table.models';
import { DataTable } from './data-table';

interface Student {
  id: number;
  nombre: string;
}

const CONFIG: TableConfig<Student> = {
  columns: [
    { key: 'id', header: 'ID', sortable: true },
    { key: 'nombre', header: 'Nombre', sortable: true },
  ],
  titleKey: 'nombre',
  searchLabel: 'Buscar por nombre',
  emptyMessage: 'No hay estudiantes registrados.',
  filters: [{ key: 'idProfesor', label: 'Profesor', options: [{ label: 'Ana Torres', value: 1 }] }],
  actions: [{ id: 'edit', label: 'Editar', icon: 'pi pi-pencil' }],
};

const NO_MATCHES = 'No se encontraron resultados para la búsqueda.';

@Component({
  imports: [DataTable],
  template: `
    <app-data-table
      [config]="config"
      [page]="list.page()"
      [query]="list.query()"
      [loading]="list.loading()"
      [error]="list.failed()"
      (queryChange)="list.setQuery($event)"
      (retry)="list.reload()"
      (action)="actions.push($event)"
    />
  `,
})
class ListHost {
  readonly config = CONFIG;
  readonly list = injectPagedList<Student>('/api/estudiantes', CONFIG);
  readonly actions: TableActionEvent<Student>[] = [];
}

/** A list with nothing but the name, as a teacher sees the students. */
@Component({
  imports: [DataTable],
  template: `<app-data-table [config]="config" [page]="list.page()" [query]="list.query()" />`,
})
class NameOnlyHost {
  readonly config: TableConfig<Student> = {
    ...CONFIG,
    columns: [{ key: 'nombre', header: 'Nombre' }],
    actions: undefined,
  };
  readonly list = injectPagedList<Student>('/api/estudiantes', this.config);
}

const NAMES = ['Carlos Ruiz', 'María Peña'];

function pageOf(total: number, pagina = 1, size = 10) {
  const count = Math.max(0, Math.min(size, total - (pagina - 1) * size));
  return {
    items: Array.from({ length: count }, (_, index) => ({
      id: (pagina - 1) * size + index + 1,
      nombre: NAMES[index % NAMES.length],
    })),
    paginaActual: pagina,
    tamanioPagina: size,
    totalRegistros: total,
    totalPaginas: Math.ceil(total / size),
  };
}

const nextList = (app: AppHarness) =>
  vi.waitFor(
    () => {
      app.fixture.detectChanges();
      return app.http.expectOne((request) => request.url === '/api/estudiantes');
    },
    { timeout: 1000 },
  );

async function openList(url = '/lista') {
  const app = await startApp();
  app.router.resetConfig([{ path: 'lista', component: ListHost }]);
  await app.router.navigateByUrl(url);
  return { app, request: await nextList(app) };
}

async function openWith(total: number, url = '/lista') {
  const { app, request } = await openList(url);
  const { params } = request.request;
  request.flush(pageOf(total, Number(params.get('pagina')), Number(params.get('tamanioPagina'))));
  await app.settle();
  return app;
}

const paramsOf = (request: {
  request: { params: { keys(): string[]; get(k: string): unknown } };
}) =>
  Object.fromEntries(
    request.request.params.keys().map((key) => [key, request.request.params.get(key)]),
  );

const urlParams = (app: AppHarness) => app.router.parseUrl(app.router.url).queryParams;

const paginator = (app: AppHarness): Paginator =>
  app.fixture.debugElement.query(By.directive(Paginator)).componentInstance;

const pageLink = (page: HTMLElement, number: number) =>
  Array.from(page.querySelectorAll<HTMLButtonElement>('.p-paginator-page')).find(
    (button) => button.textContent!.trim() === String(number),
  )!;

const search = (app: AppHarness) =>
  app.page.querySelector<HTMLInputElement>('input[type="search"]')!;

/** The row actions, which carry their label as text on a card and as their name in the table. */
const buttons = (app: AppHarness, label: string) =>
  Array.from(app.page.querySelectorAll<HTMLButtonElement>('button')).filter(
    (button) =>
      button.getAttribute('aria-label')?.startsWith(label) || button.textContent!.trim() === label,
  );

const text = (app: AppHarness) => app.page.textContent!.replace(/\s+/g, ' ');

/** Answers as a screen of the given width would. */
function screenWidth(width: number) {
  vi.stubGlobal('matchMedia', (query: string) => ({
    matches: width <= Number(/max-width: ([\d.]+)px/.exec(query)?.[1] ?? 0),
    media: query,
    addListener: () => undefined,
    removeListener: () => undefined,
    addEventListener: () => undefined,
    removeEventListener: () => undefined,
  }));
}

describe('HU-BASE-02 · data table', () => {
  beforeAll(() => {
    // jsdom does not implement it, and the select scrolls to its chosen option.
    Element.prototype.scrollIntoView = () => undefined;
  });
  beforeEach(() => screenWidth(1440));
  afterEach(() => TestBed.inject(HttpTestingController).verify());
  // Components still ask for it while they are destroyed, after each test.
  afterAll(() => vi.unstubAllGlobals());

  it('keeps the focus on a row action when its record is read again', async () => {
    const app = await openWith(2);
    const host = app.fixture.debugElement.query(By.directive(ListHost)).componentInstance;
    const button = () =>
      app.page.querySelector<HTMLButtonElement>('[aria-label="Editar María Peña"]')!;
    const focused = button();
    focused.focus();

    host.list.reload();
    (await nextList(app)).flush(pageOf(2));
    await app.settle();

    expect(button()).toBe(focused);
    expect(document.activeElement).toBe(focused);
  });

  it.each([
    ['table', 1440],
    ['cards', 360],
  ])('moves the focus to the search box when the focused row leaves the %s', async (_, width) => {
    screenWidth(width);
    const app = await openWith(2);
    const host = app.fixture.debugElement.query(By.directive(ListHost)).componentInstance;
    buttons(app, 'Editar')[1].focus();

    host.list.reload();
    (await nextList(app)).flush(pageOf(1));
    await app.settle();

    expect(document.activeElement).toBe(search(app));
  });

  it('leaves the focus alone when it is no longer in the rows', async () => {
    const app = await openWith(2);
    const host = app.fixture.debugElement.query(By.directive(ListHost)).componentInstance;
    buttons(app, 'Editar')[1].focus();
    const header = app.page.querySelector<HTMLButtonElement>('th button')!;
    header.focus();

    host.list.reload();
    (await nextList(app)).flush(pageOf(1));
    await app.settle();

    expect(document.activeElement).toBe(header);
  });

  it('asks for the first page of ten and shows the rows', async () => {
    const { app, request } = await openList();

    expect(paramsOf(request)).toEqual({ pagina: '1', tamanioPagina: '10' });
    expect(app.page.querySelector('[role="status"]')!.textContent).toContain('Cargando');
    request.flush(pageOf(128));
    await app.settle();

    expect(app.page.querySelectorAll('tbody tr')).toHaveLength(10);
    expect(text(app)).toContain('Mostrando 1 a 10 de 128');
  });

  it('HU-BASE-02 · E1 paginates on the server', async () => {
    const app = await openWith(128);

    pageLink(app.page, 3).click();
    const request = await nextList(app);
    expect(paramsOf(request)).toEqual({ pagina: '3', tamanioPagina: '10' });
    request.flush(pageOf(128, 3));
    await app.settle();

    expect(text(app)).toContain('Mostrando 21 a 30 de 128');
    expect(urlParams(app)).toEqual({ pagina: '3' });
  });

  it('HU-BASE-02 · E2 goes back to page 1 on a search, once typing stops', async () => {
    const app = await openWith(128, '/lista?pagina=3');

    typeInto(search(app), 'Pe');
    typeInto(search(app), 'Peña');
    app.http.expectNone((request) => request.url === '/api/estudiantes');
    const request = await nextList(app);

    expect(paramsOf(request)).toEqual({ pagina: '1', tamanioPagina: '10', busqueda: 'Peña' });
    request.flush(pageOf(1));
    await app.settle();
    expect(urlParams(app)).toEqual({ busqueda: 'Peña' });
    expect(search(app).value).toBe('Peña');
  });

  it('clears the search with a single press of the clear button of the field', async () => {
    const app = await openWith(1, '/lista?busqueda=Ruiz');

    // What the browser does: it empties the field, then fires `input` and its own `search` event.
    typeInto(search(app), '');
    search(app).dispatchEvent(new Event('search', { bubbles: true }));
    const request = await nextList(app);

    expect(paramsOf(request)).toEqual({ pagina: '1', tamanioPagina: '10' });
    request.flush(pageOf(1));
    await app.settle();
    expect(search(app).value).toBe('');
  });

  it('HU-BASE-02 · E3 shows one expandable card per record at 360 px', async () => {
    screenWidth(360);

    const app = await openWith(2);

    expect(app.page.querySelector('table')).toBeNull();
    const cards = app.page.querySelectorAll('p-accordion-panel');
    expect(cards).toHaveLength(2);
    const header = cards[1].querySelector('p-accordion-header')!;
    expect(header.textContent).toContain('María Peña');
    expect(header.getAttribute('aria-expanded')).toBe('false');
    buttonNamed(cards[1] as HTMLElement, 'Editar').click();
    const host = app.fixture.debugElement.query(By.directive(ListHost)).componentInstance;
    expect(host.actions).toEqual([{ id: 'edit', row: { id: 2, nombre: 'María Peña' } }]);
  });

  it('does not offer to expand a card that has nothing inside', async () => {
    screenWidth(360);
    const app = await startApp();
    app.router.resetConfig([{ path: 'lista', component: NameOnlyHost }]);
    await app.router.navigateByUrl('/lista');
    (await nextList(app)).flush(pageOf(2));
    await app.settle();

    expect(app.page.querySelector('p-accordion')).toBeNull();
    const cards = Array.from(app.page.querySelectorAll('li'), (card) => card.textContent!.trim());
    expect(cards).toEqual(NAMES);
  });

  it('names each row action and reports it with its row', async () => {
    const app = await openWith(2);

    app.page.querySelector<HTMLButtonElement>('[aria-label="Editar María Peña"]')!.click();

    const host = app.fixture.debugElement.query(By.directive(ListHost)).componentInstance;
    expect(host.actions).toEqual([{ id: 'edit', row: { id: 2, nombre: 'María Peña' } }]);
  });

  it('sorts on the server, ascending first and then descending', async () => {
    const app = await openWith(2);
    const header = () => app.page.querySelectorAll('th')[1];

    header().querySelector('button')!.click();
    let request = await nextList(app);
    expect(paramsOf(request)).toMatchObject({ ordenarPor: 'nombre', direccion: 'asc' });
    request.flush(pageOf(2));
    await app.settle();
    expect(header().getAttribute('aria-sort')).toBe('ascending');

    header().querySelector('button')!.click();
    request = await nextList(app);
    expect(paramsOf(request)).toMatchObject({ ordenarPor: 'nombre', direccion: 'desc' });
    request.flush(pageOf(2));
    await app.settle();
    expect(header().getAttribute('aria-sort')).toBe('descending');
  });

  it('keeps the rows while the next page loads, so focus is not lost', async () => {
    const app = await openWith(128);
    pageLink(app.page, 2).click();

    const request = await nextList(app);
    expect(app.page.querySelectorAll('tbody tr')).toHaveLength(10);

    request.flush(pageOf(128, 2));
    await app.settle();
  });

  it('goes back to page 1 when the page size changes', async () => {
    const app = await openWith(128, '/lista?pagina=3');

    paginator(app).onPageChange.emit({ first: 25, rows: 25, page: 1, pageCount: 6 });
    const request = await nextList(app);

    expect(paramsOf(request)).toEqual({ pagina: '1', tamanioPagina: '25' });
    request.flush(pageOf(128, 1, 25));
    await app.settle();
    expect(urlParams(app)).toEqual({ tamanioPagina: '25' });
  });

  it('offers the page sizes 10, 25 and 50', async () => {
    const app = await openWith(128);

    expect(paginator(app).rowsPerPageOptions).toEqual([10, 25, 50]);
  });

  it('filters from page 1 and clears every filter', async () => {
    const app = await openWith(128, '/lista?pagina=3&busqueda=Ruiz');

    app.page.querySelector<HTMLElement>('p-select [role="combobox"]')!.click();
    await app.settle();
    const option = await vi.waitFor(() => {
      app.fixture.detectChanges();
      const found = Array.from(document.querySelectorAll<HTMLElement>('[role="option"]')).find(
        (element) => element.textContent!.includes('Ana Torres'),
      );
      expect(found).toBeDefined();
      return found!;
    });
    option.click();
    let request = await nextList(app);
    expect(paramsOf(request)).toEqual({
      pagina: '1',
      tamanioPagina: '10',
      busqueda: 'Ruiz',
      idProfesor: '1',
    });
    request.flush(pageOf(1));
    await app.settle();

    buttonNamed(app.page, 'Limpiar filtros').click();
    request = await nextList(app);
    expect(paramsOf(request)).toEqual({ pagina: '1', tamanioPagina: '10' });
    request.flush(pageOf(128));
    await app.settle();
    expect(urlParams(app)).toEqual({});
    expect(search(app).value).toBe('');
  });

  it('replaces invalid URL parameters with the defaults', async () => {
    const { app, request } = await openList(
      '/lista?pagina=-2&tamanioPagina=999&direccion=up&ordenarPor=clave&otro=1',
    );

    expect(paramsOf(request)).toEqual({ pagina: '1', tamanioPagina: '10' });
    request.flush(pageOf(2));
    await app.settle();

    expect(app.router.url).toBe('/lista');
  });

  it('shows the previous page when the last one is left without records', async () => {
    const app = await openWith(21, '/lista?pagina=3');
    const host = app.fixture.debugElement.query(By.directive(ListHost)).componentInstance;

    host.list.reload();
    (await nextList(app)).flush(pageOf(20, 3));
    const request = await nextList(app);

    expect(paramsOf(request)).toMatchObject({ pagina: '2' });
    request.flush(pageOf(20, 2));
    await app.settle();
    expect(text(app)).toContain('Mostrando 11 a 20 de 20');
  });

  it('never lets a late response replace a newer one', async () => {
    const app = await openWith(128);
    pageLink(app.page, 2).click();
    const older = await nextList(app);

    pageLink(app.page, 3).click();
    const newer = await nextList(app);

    expect(older.cancelled).toBe(true);
    newer.flush(pageOf(128, 3));
    await app.settle();
    expect(text(app)).toContain('Mostrando 21 a 30 de 128');
  });

  it('offers a retry after a failure and keeps the filters', async () => {
    const { app, request } = await openList('/lista?busqueda=Ruiz&idProfesor=1');
    request.error(new ProgressEvent('error'));
    await app.settle();
    expect(search(app).value).toBe('Ruiz');

    buttonNamed(app.page, 'Reintentar').click();
    const again = await nextList(app);

    expect(paramsOf(again)).toMatchObject({ busqueda: 'Ruiz', idProfesor: '1' });
    again.flush(pageOf(1));
    await app.settle();
    expect(app.page.querySelectorAll('tbody tr')).toHaveLength(1);
  });

  it.each([
    ['/lista', 'No hay estudiantes registrados.'],
    ['/lista?busqueda=zzz', NO_MATCHES],
    ['/lista?idProfesor=1', NO_MATCHES],
  ])('explains an empty result for %s', async (url, message) => {
    const app = await openWith(0, url);

    expect(text(app)).toContain(message);
    expect(app.page.querySelector('table')).toBeNull();
  });
});
