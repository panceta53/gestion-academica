import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { ADMIN, AppHarness, buttonNamed, preloadLazyPages, TEACHER } from '../../../testing';
import { SessionUser } from '../../core/auth/session.models';
import {
  alerts,
  answer,
  answerList,
  confirmDeletion,
  dialog,
  dialogTitle,
  nameField,
  nextList,
  noWrites,
  openEdit,
  pageOf,
  rows,
  save,
  text,
  visit,
  write,
} from '../people/people.testing';

const URL = '/api/profesores';
const ANA = { id: 1, nombre: 'Ana Tores' };
const LUIS = { id: 2, nombre: 'Luis Mora' };

async function openTeachers(items = [ANA, LUIS], user: SessionUser = ADMIN) {
  const app = await visit('/profesores', user);
  await answerList(app, URL, pageOf(items));
  return app;
}

async function openNew(app: AppHarness) {
  buttonNamed(app.page, 'Nuevo profesor').click();
  return nameField(app);
}

describe('teachers page', () => {
  beforeAll(preloadLazyPages, 30_000);
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('HU-PRO-01 · E1 shows the first page of ten with its report', async () => {
    const app = await visit('/profesores');
    const request = await nextList(app, URL);
    expect(request.request.urlWithParams).toBe(`${URL}?pagina=1&tamanioPagina=10`);
    const ten = Array.from({ length: 10 }, (_, index) => ({
      id: index + 1,
      nombre: `Profesor ${index + 1}`,
    }));

    answer(app, request, pageOf(ten, 12));
    await app.settle();

    expect(app.page.querySelector('h1')!.textContent).toContain('Profesores');
    expect(rows(app)).toHaveLength(10);
    expect(text(app)).toContain('Mostrando 1 a 10 de 12');
  });

  it('HU-PRO-01 · E2 gives a teacher the table without any way to change it', async () => {
    const app = await openTeachers([ANA, LUIS], TEACHER);

    expect(rows(app)).toEqual(['Ana Tores', 'Luis Mora']);
    expect(text(app)).not.toContain('Nuevo profesor');
    expect(text(app)).not.toContain('Acciones');
    expect(app.page.querySelector('[aria-label^="Editar"]')).toBeNull();
    expect(app.page.querySelector('[aria-label^="Eliminar"]')).toBeNull();
  });

  it('says when there are no teachers yet', async () => {
    const app = await openTeachers([]);

    expect(text(app)).toContain('No hay profesores registrados.');
  });

  it('HU-PRO-02 · E1 edits a teacher and says so', async () => {
    const app = await openTeachers();

    const input = await openEdit(app, 'Ana Tores');
    expect(dialogTitle(app)).toBe('Editar profesor');
    await save(app, input, 'Ana Torres');
    const request = await write(app, 'PUT', `${URL}/1`);
    expect(request.request.body).toEqual({ nombre: 'Ana Torres' });
    answer(app, request, { id: 1, nombre: 'Ana Torres' });
    await answerList(app, URL, pageOf([{ id: 1, nombre: 'Ana Torres' }, LUIS]));

    expect(alerts(app, 'success')).toEqual(['Profesor actualizado correctamente.']);
    expect(rows(app)).toContain('Ana Torres');
  });

  it('creates a teacher, says so and searches for it', async () => {
    const app = await openTeachers();
    const input = await openNew(app);
    expect(dialogTitle(app)).toBe('Nuevo profesor');

    await save(app, input, 'Marta Gil');
    answer(app, await write(app, 'POST', URL), { id: 3, nombre: 'Marta Gil' }, 201);
    const list = await nextList(app, URL);
    expect(list.request.params.get('busqueda')).toBe('Marta Gil');
    answer(app, list, pageOf([{ id: 3, nombre: 'Marta Gil' }]));
    await app.settle();

    expect(alerts(app, 'success')).toEqual(['Profesor creado correctamente.']);
  });

  it('sends nothing with a name that is too short', async () => {
    const app = await openTeachers();

    await save(app, await openNew(app), 'Ma');

    expect(dialog(app)!.textContent).toContain('El nombre debe tener entre 3 y 100 caracteres.');
    noWrites(app);
  });

  it('deletes after confirming and says so', async () => {
    const app = await openTeachers();

    await confirmDeletion(app, 'Luis Mora');
    answer(app, await write(app, 'DELETE', `${URL}/2`), null, 204);
    await answerList(app, URL, pageOf([ANA]));

    expect(alerts(app, 'success')).toEqual(['Profesor eliminado correctamente.']);
    expect(rows(app)).toEqual(['Ana Tores']);
  });

  it.each([
    ['HU-PRO-02 · E2', 'No se puede eliminar: el profesor está vinculado a un usuario.'],
    ['HU-PRO-02 · E3', 'No se puede eliminar: el profesor tiene 7 notas registradas.'],
  ])('%s reports why a teacher stays', async (_, reason) => {
    const app = await openTeachers();

    await confirmDeletion(app, 'Luis Mora');
    answer(app, await write(app, 'DELETE', `${URL}/2`), { detail: reason }, 409);
    await app.settle();

    expect(alerts(app, 'error')).toEqual([reason]);
    expect(rows(app)).toEqual(['Ana Tores', 'Luis Mora']);
  });
});
