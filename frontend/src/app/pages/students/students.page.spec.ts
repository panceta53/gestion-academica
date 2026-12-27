import { HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import {
  ADMIN,
  AppHarness,
  buttonNamed,
  preloadLazyPages,
  startApp,
  TEACHER,
  typeInto,
} from '../../../testing';
import { SessionUser } from '../../core/auth/session.models';

const URL = '/api/estudiantes';
const NAME_MESSAGE = 'El nombre debe tener entre 3 y 100 caracteres.';
const UNEXPECTED_MESSAGE = 'No fue posible completar la operación. Intente de nuevo.';
const CARLOS = { id: 1, nombre: 'Carlos Ruiz' };
const MARIA = { id: 2, nombre: 'María Peña' };

function pageOf(items: { id: number; nombre: string }[], total = items.length) {
  return {
    items,
    paginaActual: 1,
    tamanioPagina: 10,
    totalRegistros: total,
    totalPaginas: Math.ceil(total / 10),
  };
}

const nextList = (app: AppHarness) =>
  vi.waitFor(
    () => {
      app.fixture.detectChanges();
      return app.http.expectOne((request) => request.url === URL && request.method === 'GET');
    },
    { timeout: 1000 },
  );

const write = (app: AppHarness, method: string, url: string) =>
  vi.waitFor(() => app.http.expectOne({ method, url }), { timeout: 500 });

const noWrites = (app: AppHarness) => app.http.expectNone((request) => request.method !== 'GET');

// `settle` waits for the pending requests, so it is only used once every one is answered.
function answer(app: AppHarness, request: TestRequest, body: unknown, status = 200) {
  request.flush(body as object, { status, statusText: String(status) });
  app.fixture.detectChanges();
}

/** Like `app.open`, without waiting for the list the page asks for. */
async function visit(url: string, user: SessionUser = ADMIN) {
  const app = await startApp();
  const navigation = app.router.navigateByUrl(url);
  (await app.nextRequest('/api/auth/me')).flush(user);
  await navigation;
  return app;
}

async function answerList(app: AppHarness, body: unknown, status = 200) {
  answer(app, await nextList(app), body, status);
  await app.settle();
}

async function openStudents(items = [CARLOS, MARIA], user: SessionUser = ADMIN) {
  const app = await visit('/estudiantes', user);
  await answerList(app, pageOf(items));
  return app;
}

const reloadWith = (app: AppHarness, items: { id: number; nombre: string }[]) =>
  answerList(app, pageOf(items));

const text = (app: AppHarness) => app.page.textContent!.replace(/\s+/g, ' ');
const rows = (app: AppHarness) =>
  Array.from(app.page.querySelectorAll('tbody tr'), (row) =>
    row.querySelectorAll('td')[1].textContent!.trim(),
  );
const dialog = (app: AppHarness) => app.page.querySelector<HTMLElement>('.form-dialog');
const dialogTitle = (app: AppHarness) => dialog(app)!.querySelector('h2')!.textContent!.trim();
const rowButton = (app: AppHarness, label: string) =>
  app.page.querySelector<HTMLButtonElement>(`[aria-label="${label}"]`)!;
/** PrimeNG appends the confirm dialog to the body. */
const confirmation = () => document.querySelector<HTMLElement>('.p-confirmdialog')!;
/** The toast is appended inside the application. */
const alerts = (app: AppHarness, severity: 'success' | 'error') =>
  Array.from(app.page.querySelectorAll(`.p-toast-message-${severity} .p-toast-detail`), (alert) =>
    alert.textContent!.trim(),
  );

const searchBox = (app: AppHarness) =>
  app.page.querySelector<HTMLInputElement>('input[type="search"]')!;

async function nameField(app: AppHarness) {
  await app.settle();
  return vi.waitFor(() => {
    app.fixture.detectChanges();
    const input = app.page.querySelector<HTMLInputElement>('.form-dialog input');
    expect(input).not.toBeNull();
    return input!;
  });
}

async function openNew(app: AppHarness) {
  buttonNamed(app.page, 'Nuevo estudiante').click();
  return nameField(app);
}

async function openEdit(app: AppHarness, name: string) {
  rowButton(app, `Editar ${name}`).click();
  return nameField(app);
}

async function save(app: AppHarness, input: HTMLInputElement, name: string) {
  typeInto(input, name);
  buttonNamed(dialog(app)!, 'Guardar').click();
  app.fixture.detectChanges();
}

async function confirmDeletion(app: AppHarness, name: string) {
  rowButton(app, `Eliminar ${name}`).click();
  await app.settle();
  buttonNamed(confirmation(), 'Eliminar').click();
  app.fixture.detectChanges();
}

describe('students page', () => {
  beforeAll(preloadLazyPages, 30_000);
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('HU-EST-01 · E1 shows the first page of ten with its report', async () => {
    const app = await visit('/estudiantes');
    const request = await nextList(app);
    expect(request.request.urlWithParams).toBe(`${URL}?pagina=1&tamanioPagina=10`);
    const ten = Array.from({ length: 10 }, (_, index) => ({
      id: index + 1,
      nombre: `Estudiante ${index + 1}`,
    }));

    answer(app, request, pageOf(ten, 128));
    await app.settle();

    expect(app.page.querySelector('h1')!.textContent).toContain('Estudiantes');
    expect(Array.from(app.page.querySelectorAll('th'), (th) => th.textContent!.trim())).toEqual([
      'ID',
      'Nombre',
      'Acciones',
    ]);
    expect(rows(app)).toHaveLength(10);
    expect(text(app)).toContain('Mostrando 1 a 10 de 128');
  });

  it('HU-EST-01 · E2 gives a teacher the table without any way to change it', async () => {
    const app = await openStudents([CARLOS, MARIA], TEACHER);

    expect(rows(app)).toEqual(['Carlos Ruiz', 'María Peña']);
    expect(text(app)).not.toContain('Nuevo estudiante');
    expect(text(app)).not.toContain('Acciones');
    expect(app.page.querySelector('[aria-label^="Editar"]')).toBeNull();
    expect(app.page.querySelector('[aria-label^="Eliminar"]')).toBeNull();
  });

  it('HU-EST-01 · E3 explains a search without matches', async () => {
    const app = await openStudents();

    typeInto(app.page.querySelector<HTMLInputElement>('input[type="search"]')!, 'Zzz');
    const request = await nextList(app);
    expect(request.request.params.get('busqueda')).toBe('Zzz');
    answer(app, request, pageOf([]));
    await app.settle();

    expect(text(app)).toContain('No se encontraron resultados para la búsqueda.');
  });

  it('says when there are no students yet', async () => {
    const app = await openStudents([]);

    expect(text(app)).toContain('No hay estudiantes registrados.');
  });

  it('asks for the same page again after a server error', async () => {
    const app = await visit('/estudiantes?pagina=2');
    await answerList(app, null, 500);
    expect(text(app)).toContain(UNEXPECTED_MESSAGE);

    buttonNamed(app.page, 'Reintentar').click();
    const again = await nextList(app);

    expect(again.request.params.get('pagina')).toBe('2');
    answer(app, again, { ...pageOf([CARLOS], 11), paginaActual: 2 });
    await app.settle();
    expect(rows(app)).toEqual(['Carlos Ruiz']);
  });

  it('HU-EST-02 · E1 creates a student, says so and shows it', async () => {
    const app = await openStudents([CARLOS]);
    const input = await openNew(app);
    expect(dialogTitle(app)).toBe('Nuevo estudiante');

    await save(app, input, '  María Peña ');
    const request = await write(app, 'POST', URL);
    expect(request.request.body).toEqual({ nombre: 'María Peña' });
    answer(app, request, MARIA, 201);
    await reloadWith(app, [CARLOS, MARIA]);

    expect(alerts(app, 'success')).toEqual(['Estudiante creado correctamente.']);
    expect(rows(app)).toContain('María Peña');
    await vi.waitFor(() => expect(dialog(app)).toBeNull());
  });

  it.each(['Ma', '   ', '', 'a'.repeat(101)])(
    'HU-EST-02 · E2 sends nothing with the name "%s"',
    async (name) => {
      const app = await openStudents();

      await save(app, await openNew(app), name);

      expect(dialog(app)!.textContent).toContain(NAME_MESSAGE);
      noWrites(app);
    },
  );

  it('HU-EST-02 · E3 deletes after confirming and removes the row', async () => {
    const app = await openStudents();

    rowButton(app, 'Eliminar María Peña').click();
    await app.settle();
    expect(confirmation().textContent).toContain('¿Desea eliminar a "María Peña"?');
    noWrites(app);
    buttonNamed(confirmation(), 'Eliminar').click();
    answer(app, await write(app, 'DELETE', `${URL}/2`), null, 204);
    await reloadWith(app, [CARLOS]);

    expect(alerts(app, 'success')).toEqual(['Estudiante eliminado correctamente.']);
    expect(rows(app)).toEqual(['Carlos Ruiz']);
  });

  it('HU-EST-02 · E4 reports why a student with grades stays', async () => {
    const app = await openStudents();
    const reason = 'No se puede eliminar: el estudiante tiene 4 notas registradas.';

    await confirmDeletion(app, 'Carlos Ruiz');
    answer(app, await write(app, 'DELETE', `${URL}/1`), { detail: reason }, 409);
    await app.settle();

    expect(alerts(app, 'error')).toEqual([reason]);
    expect(alerts(app, 'success')).toEqual([]);
    expect(rows(app)).toEqual(['Carlos Ruiz', 'María Peña']);
  });

  it('reloads the table when the student to delete no longer exists', async () => {
    const app = await openStudents();

    await confirmDeletion(app, 'María Peña');
    answer(app, await write(app, 'DELETE', `${URL}/2`), null, 404);
    await reloadWith(app, [CARLOS]);

    expect(alerts(app, 'error')).toEqual(['El registro ya no existe.']);
    expect(rows(app)).toEqual(['Carlos Ruiz']);
  });

  it('edits a student starting from its name and says so', async () => {
    const app = await openStudents();

    const input = await openEdit(app, 'María Peña');
    expect(dialogTitle(app)).toBe('Editar estudiante');
    expect(input.value).toBe('María Peña');
    await save(app, input, 'María Peña Núñez');
    const request = await write(app, 'PUT', `${URL}/2`);
    expect(request.request.body).toEqual({ nombre: 'María Peña Núñez' });
    answer(app, request, { id: 2, nombre: 'María Peña Núñez' });
    await reloadWith(app, [CARLOS, { id: 2, nombre: 'María Peña Núñez' }]);

    expect(alerts(app, 'success')).toEqual(['Estudiante actualizado correctamente.']);
    expect(rows(app)).toContain('María Peña Núñez');
  });

  it.each([
    ['after the confirmation is gone', true],
    ['while the confirmation is still closing', false],
  ])('moves the focus to the search box when the deletion ends %s', async (_, closed) => {
    const app = await openStudents();
    rowButton(app, 'Eliminar María Peña').focus();

    await confirmDeletion(app, 'María Peña');
    const request = await write(app, 'DELETE', `${URL}/2`);
    if (closed) await vi.waitFor(() => expect(confirmation()).toBeNull());
    answer(app, request, null, 204);
    await reloadWith(app, [CARLOS]);

    await vi.waitFor(() => expect(confirmation()).toBeNull());
    expect(document.activeElement).toBe(searchBox(app));
  });

  it('keeps the focus on the edit button of the student just saved', async () => {
    const app = await openStudents();
    rowButton(app, 'Editar María Peña').focus();

    await save(app, await openEdit(app, 'María Peña'), 'María Peña Núñez');
    answer(app, await write(app, 'PUT', `${URL}/2`), { id: 2, nombre: 'María Peña Núñez' });
    await reloadWith(app, [CARLOS, { id: 2, nombre: 'María Peña Núñez' }]);
    await vi.waitFor(() => expect(dialog(app)).toBeNull());

    expect(document.activeElement).toBe(rowButton(app, 'Editar María Peña Núñez'));
  });

  it('searches for the student just created, from the first page', async () => {
    const app = await visit('/estudiantes?pagina=3&ordenarPor=id&direccion=desc');
    await answerList(app, { ...pageOf([CARLOS], 21), paginaActual: 3 });

    await save(app, await openNew(app), 'maría peña');
    answer(app, await write(app, 'POST', URL), MARIA, 201);
    const list = await nextList(app);

    // The name the server saved, not what was typed.
    expect(list.request.urlWithParams).toBe(
      `${URL}?pagina=1&tamanioPagina=10&ordenarPor=id&direccion=desc&busqueda=Mar%C3%ADa%20Pe%C3%B1a`,
    );
    answer(app, list, pageOf([MARIA]));
    await app.settle();
    expect(searchBox(app).value).toBe('María Peña');
  });

  it('asks again when the table already searches for the new name', async () => {
    const app = await visit('/estudiantes?busqueda=Mar%C3%ADa%20Pe%C3%B1a');
    await answerList(app, pageOf([MARIA]));

    await save(app, await openNew(app), 'María Peña');
    answer(app, await write(app, 'POST', URL), { id: 3, nombre: 'María Peña' }, 201);
    const list = await nextList(app);

    expect(list.request.params.get('busqueda')).toBe('María Peña');
    expect(list.request.params.get('pagina')).toBe('1');
    answer(app, list, pageOf([MARIA, { id: 3, nombre: 'María Peña' }]));
    await app.settle();
  });

  it('starts the form empty when creating after editing', async () => {
    const app = await openStudents();
    await openEdit(app, 'María Peña');
    buttonNamed(dialog(app)!, 'Cancelar').click();
    await app.settle();
    await vi.waitFor(() => expect(dialog(app)).toBeNull());
    noWrites(app);

    const input = await openNew(app);

    expect(dialogTitle(app)).toBe('Nuevo estudiante');
    expect(input.value).toBe('');
  });

  it('sends a student only once while it is being saved', async () => {
    const app = await openStudents();
    const input = await openNew(app);

    await save(app, input, 'Elena Ríos');
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    buttonNamed(dialog(app)!, 'Guardar').click();
    app.fixture.detectChanges();

    answer(app, await write(app, 'POST', URL), { id: 3, nombre: 'Elena Ríos' }, 201);
    await reloadWith(app, [CARLOS, MARIA]);
  });

  it('shows the message of the server under the field and stays open', async () => {
    const app = await openStudents();
    const input = await openNew(app);

    await save(app, input, 'Elena Ríos');
    answer(
      app,
      await write(app, 'POST', URL),
      { errors: { nombre: ['El nombre no es válido.'] } },
      400,
    );
    await app.settle();

    expect(dialog(app)!.textContent).toContain('El nombre no es válido.');
    expect(input.value).toBe('Elena Ríos');
    await save(app, input, 'Elena Rojas');
    answer(app, await write(app, 'POST', URL), { id: 3, nombre: 'Elena Rojas' }, 201);
    await reloadWith(app, [CARLOS, MARIA]);
  });

  it('closes the form and reloads when the student being edited no longer exists', async () => {
    const app = await openStudents();

    await save(app, await openEdit(app, 'María Peña'), 'María Peña Núñez');
    answer(app, await write(app, 'PUT', `${URL}/2`), null, 404);
    await reloadWith(app, [CARLOS]);

    expect(alerts(app, 'error')).toEqual(['El registro ya no existe.']);
    await vi.waitFor(() => expect(dialog(app)).toBeNull());
    expect(rows(app)).toEqual(['Carlos Ruiz']);
  });

  it.each([
    [403, 'No tiene permisos para realizar esta acción.'],
    [500, UNEXPECTED_MESSAGE],
  ])('keeps the form open and usable after a %i', async (status, message) => {
    const app = await openStudents();
    const input = await openNew(app);

    await save(app, input, 'Elena Ríos');
    answer(app, await write(app, 'POST', URL), null, status);
    await app.settle();

    expect(alerts(app, 'error')).toEqual([message]);
    expect(input.value).toBe('Elena Ríos');
    expect(buttonNamed(dialog(app)!, 'Guardar').disabled).toBe(false);
  });
});
