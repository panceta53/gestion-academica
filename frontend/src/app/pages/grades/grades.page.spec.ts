import { HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import {
  ADMIN,
  AppHarness,
  buttonNamed,
  fakeListLayout,
  preloadLazyPages,
  restoreListLayout,
  TEACHER,
  typeInto,
} from '../../../testing';
import { SessionUser } from '../../core/auth/session.models';
import {
  alerts,
  answer,
  answerList,
  confirmation,
  confirmDeletion,
  dialog,
  dialogTitle,
  nextList,
  noWrites,
  openEdit,
  pageOf,
  rows,
  text,
  visit,
  write,
} from '../people/people.testing';

const URL = '/api/notas';
const STUDENTS = '/api/estudiantes';
const TEACHERS = '/api/profesores';
const NAME_MESSAGE = 'El nombre debe tener entre 3 y 100 caracteres.';
const VALUE_MESSAGE = 'El valor debe estar entre 0.00 y 5.00.';
const STUDENT_MESSAGE = 'Seleccione un estudiante.';
const TEACHER_MESSAGE = 'Seleccione un profesor.';
const FORBIDDEN_MESSAGE = 'No tiene permisos para realizar esta acción.';

const CARLOS = { id: 1, nombre: 'Carlos Ruiz' };
const ANA = { id: 1, nombre: 'Ana Torres' };
const PARCIAL = {
  id: 7,
  nombre: 'Parcial 1',
  idProfesor: 1,
  nombreProfesor: 'Ana Torres',
  idEstudiante: 1,
  nombreEstudiante: 'Carlos Ruiz',
  valor: 4,
};
const LOW = { ...PARCIAL, id: 6, nombre: 'Taller', valor: 2.99 };

/** jsdom has no media queries, and PrimeNG overlays ask for them. */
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

async function openGrades(
  items = [PARCIAL, LOW],
  user: SessionUser = ADMIN,
  url = '/notas',
  total = items.length,
) {
  const app = await visit(url, user);
  await answerList(app, URL, pageOf(items, total));
  return app;
}

const headers = (app: AppHarness) =>
  Array.from(app.page.querySelectorAll('th'), (th) => th.textContent!.trim());

const field = (app: AppHarness, label: string) => {
  const found = Array.from(dialog(app)!.querySelectorAll('app-form-field')).find(
    (element) => element.querySelector('label')!.textContent!.replace('*', '').trim() === label,
  );
  if (!found) throw new Error(`There is no field named "${label}"`);
  return found as HTMLElement;
};
const input = (app: AppHarness, label: string) => field(app, label).querySelector('input')!;
const errorOf = (app: AppHarness, label: string) =>
  field(app, label).querySelector('.error')?.textContent?.trim();

const optionNames = () =>
  Array.from(document.querySelectorAll('.p-autocomplete-option'), (option) =>
    option.textContent!.trim(),
  );

/** Opens a remote selector and answers its query. */
async function suggest(
  app: AppHarness,
  selector: HTMLElement,
  url: string,
  items: { id: number; nombre: string }[],
): Promise<TestRequest> {
  selector.querySelector<HTMLButtonElement>('button.p-autocomplete-dropdown')!.click();
  const request = await nextList(app, url);
  answer(app, request, pageOf(items));
  await app.settle();
  return request;
}

const findOption = (app: AppHarness, name: string) =>
  vi.waitFor(() => {
    app.fixture.detectChanges();
    const found = Array.from(document.querySelectorAll<HTMLElement>('.p-autocomplete-option')).find(
      (element) => element.textContent!.trim() === name,
    );
    expect(found).toBeDefined();
    return found!;
  });

/** Resolves when PrimeNG stops hiding the element to start its entering motion. */
const unhidden = (element: HTMLElement) =>
  new Promise<void>((resolve) => {
    if (element.style.display !== 'none') return resolve();
    const observer = new MutationObserver(() => {
      if (element.style.display === 'none') return;
      observer.disconnect();
      resolve();
    });
    observer.observe(element, { attributes: true, attributeFilter: ['style'] });
  });

/**
 * The option, once its panel has started to enter. Until then PrimeNG keeps the panel hidden and, on
 * entering, opens again a list that was closed meanwhile. It is waited for as an event: in jsdom
 * entering can take longer than `vi.waitFor` keeps asking.
 */
async function shownOption(app: AppHarness, name: string): Promise<HTMLElement> {
  await unhidden((await findOption(app, name)).closest<HTMLElement>('p-motion')!);
  return findOption(app, name);
}

async function pick(app: AppHarness, name: string) {
  (await shownOption(app, name)).click();
  app.fixture.detectChanges();
}

async function choose(
  app: AppHarness,
  selector: HTMLElement,
  url: string,
  record: { id: number; nombre: string },
) {
  await suggest(app, selector, url, [record]);
  await pick(app, record.nombre);
  await app.settle();
}

const filter = (app: AppHarness, label: string) =>
  Array.from(app.page.querySelectorAll<HTMLElement>('app-filter-bar app-remote-select')).find(
    (element) => element.querySelector('input')!.getAttribute('aria-label') === label,
  )!;

const MIN = 'Valor mínimo';
const MAX = 'Valor máximo';
const ORDER_MESSAGE = 'El valor mínimo no puede ser mayor que el máximo.';

const bound = (app: AppHarness, label: string) =>
  app.page.querySelector<HTMLInputElement>(`app-filter-bar input[aria-label="${label}"]`)!;
const rangeError = (app: AppHarness) =>
  app.page.querySelector('app-range-filter [role="alert"]')?.textContent?.trim();
/** Longer than the pause after which the inputs report what was typed. */
const pause = async (app: AppHarness) => {
  await new Promise((resolve) => setTimeout(resolve, 400));
  app.fixture.detectChanges();
};

async function openNew(app: AppHarness) {
  buttonNamed(app.page, 'Nueva nota').click();
  await app.settle();
}

async function submit(app: AppHarness) {
  buttonNamed(dialog(app)!, 'Guardar').click();
  app.fixture.detectChanges();
}

/** Fills the form of a new grade; the teacher is only asked to the administrator. */
async function fill(app: AppHarness, name: string, value: string, withTeacher = false) {
  typeInto(input(app, 'Nombre de la nota'), name);
  await choose(app, field(app, 'Estudiante'), STUDENTS, CARLOS);
  if (withTeacher) await choose(app, field(app, 'Profesor'), TEACHERS, ANA);
  typeInto(input(app, 'Valor (0.00 a 5.00)'), value);
}

/** PrimeNG reads `code`, Angular reads `key`; a browser sends both. */
async function press(app: AppHarness, target: Element, key: 'ArrowDown' | 'Enter' | 'Escape') {
  target.dispatchEvent(
    new KeyboardEvent('keydown', { key, code: key, bubbles: true, cancelable: true }),
  );
  app.fixture.detectChanges();
  await app.settle();
}

const listOpen = (app: AppHarness, label: string) =>
  input(app, label).getAttribute('aria-expanded') === 'true';

/** PrimeNG closes the list on a later task. */
const expectListClosed = (app: AppHarness, label: string) =>
  vi.waitFor(() => {
    app.fixture.detectChanges();
    expect(listOpen(app, label)).toBe(false);
  });

describe('grades page', () => {
  beforeAll(preloadLazyPages, 30_000);
  // After the last component is destroyed, which also asks for media queries.
  afterAll(() => {
    restoreListLayout();
    vi.unstubAllGlobals();
  });
  beforeEach(() => {
    fakeListLayout();
    screenWidth(1440);
  });
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    document.querySelectorAll('.p-autocomplete-overlay').forEach((overlay) => overlay.remove());
  });

  describe('HU-NOT-01', () => {
    it('lists the grades with both names, two decimals and a tag by value', async () => {
      const app = await openGrades();

      expect(app.page.querySelector('h1')!.textContent).toContain('Notas');
      expect(headers(app)).toEqual(['Nota', 'Estudiante', 'Profesor', 'Valor', 'Acciones']);
      expect(rows(app)).toEqual(['Parcial 1', 'Taller']);
      const tags = Array.from(app.page.querySelectorAll('tbody .p-tag'));
      expect(tags.map((tag) => tag.textContent!.trim())).toEqual(['4.00', '2.99']);
      expect(tags[0].classList).toContain('p-tag-success');
      expect(tags[1].classList).toContain('p-tag-danger');
    });

    it('shows 3.00 as passing', async () => {
      const app = await openGrades([{ ...PARCIAL, valor: 3 }]);

      expect(app.page.querySelector('tbody .p-tag')!.classList).toContain('p-tag-success');
    });

    it('titles a card with the grade and the student, with the value beside', async () => {
      screenWidth(360);

      const app = await openGrades([PARCIAL]);

      const header = app.page.querySelector('p-accordion-header')!;
      expect(header.querySelector('.value')!.textContent!.trim()).toBe('Parcial 1 · Carlos Ruiz');
      expect(header.querySelector('.p-tag')!.textContent!.trim()).toBe('4.00');
      const details = Array.from(app.page.querySelectorAll('dt'), (term) =>
        term.textContent!.trim(),
      );
      expect(details).toEqual(['Profesor']);
    });

    it('an order by id kept in an old link falls back to the default one', async () => {
      const app = await visit('/notas?ordenarPor=id&direccion=asc');

      const request = await nextList(app, URL);

      expect(request.request.urlWithParams).toBe(`${URL}?pagina=1&tamanioPagina=10`);
      answer(app, request, pageOf([PARCIAL]));
      await app.settle();
      expect(app.router.url).toBe('/notas');
      expect(rows(app)).toEqual(['Parcial 1']);
    });

    it('says there are none yet', async () => {
      const app = await openGrades([]);

      expect(text(app)).toContain('No hay notas registradas.');
    });

    it('E1 filters by a student searched on the server, a page at a time', async () => {
      const app = await openGrades([PARCIAL], ADMIN, '/notas', 640);

      const search = await suggest(app, filter(app, 'Estudiante'), STUDENTS, [CARLOS]);
      expect(search.request.params.get('tamanioPagina')).toBe('25');
      await pick(app, 'Carlos Ruiz');

      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(`${URL}?pagina=1&tamanioPagina=10&idEstudiante=1`);
      const six = Array.from({ length: 6 }, (_, index) => ({ ...PARCIAL, id: index + 1 }));
      answer(app, request, pageOf(six));
      answer(app, await nextList(app, `${STUDENTS}/1`), CARLOS);
      await app.settle();

      expect(rows(app)).toHaveLength(6);
      expect(text(app)).toContain('Mostrando 1 a 6 de 6');
    });

    it('E2 a teacher has no teacher column nor filter', async () => {
      const app = await openGrades([PARCIAL], TEACHER, '/notas', 40);

      expect(headers(app)).toEqual(['Nota', 'Estudiante', 'Valor', 'Acciones']);
      expect(filter(app, 'Profesor')).toBeUndefined();
      expect(filter(app, 'Estudiante')).toBeDefined();
      expect(text(app)).toContain('de 40');
    });

    it('E3 clearing the filters goes back to the whole list on page 1', async () => {
      const app = await visit('/notas?pagina=2&busqueda=Par&idEstudiante=1&idProfesor=1');
      answer(app, await nextList(app, URL), pageOf([PARCIAL], 11));
      answer(app, await nextList(app, `${STUDENTS}/1`), CARLOS);
      answer(app, await nextList(app, `${TEACHERS}/1`), ANA);
      await app.settle();

      buttonNamed(app.page, 'Limpiar filtros').click();

      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(`${URL}?pagina=1&tamanioPagina=10`);
      answer(app, request, pageOf([PARCIAL, LOW]));
      await app.settle();
      expect(app.router.url).toBe('/notas');
      await vi.waitFor(() =>
        expect(filter(app, 'Estudiante').querySelector('input')!.value).toBe(''),
      );
    });

    it('a reload with filters applies the three and restores the names', async () => {
      const app = await visit('/notas?busqueda=Par&idEstudiante=1&idProfesor=1');
      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(
        `${URL}?pagina=1&tamanioPagina=10&busqueda=Par&idEstudiante=1&idProfesor=1`,
      );
      answer(app, request, pageOf([PARCIAL]));
      answer(app, await nextList(app, `${STUDENTS}/1`), CARLOS);
      answer(app, await nextList(app, `${TEACHERS}/1`), ANA);
      await app.settle();

      await vi.waitFor(() => {
        app.fixture.detectChanges();
        expect(filter(app, 'Estudiante').querySelector('input')!.value).toBe('Carlos Ruiz');
        expect(filter(app, 'Profesor').querySelector('input')!.value).toBe('Ana Torres');
      });
    });

    it('ignores a filter in the URL that is not a number', async () => {
      const app = await openGrades([PARCIAL], ADMIN, '/notas?idEstudiante=abc');

      expect(app.router.url).toBe('/notas');
    });

    it('a teacher asking for another teacher in the URL is told so and gets no data', async () => {
      const app = await visit('/notas?idProfesor=2', TEACHER);
      const request = await nextList(app, URL);
      expect(request.request.params.get('idProfesor')).toBe('2');

      answer(app, request, { detail: FORBIDDEN_MESSAGE }, 403);
      await app.settle();

      expect(alerts(app, 'error')).toEqual([FORBIDDEN_MESSAGE]);
      expect(app.page.querySelector('app-data-table .state')!.textContent).toContain(
        FORBIDDEN_MESSAGE,
      );
      expect(app.page.querySelector('tbody')).toBeNull();
    });

    it('orders by the column with the name the API knows', async () => {
      const app = await openGrades();

      buttonNamed(app.page, 'Estudiante').click();

      const request = await nextList(app, URL);
      expect(request.request.params.get('ordenarPor')).toBe('estudiante');
      answer(app, request, pageOf([PARCIAL]));
      await app.settle();
      expect(app.page.querySelectorAll('th')[1].getAttribute('aria-sort')).toBe('ascending');
    });
  });

  describe('filtering by value', () => {
    it('offers both bounds to every role, as decimal inputs', async () => {
      const app = await openGrades([PARCIAL], TEACHER);

      expect(bound(app, MIN).getAttribute('inputmode')).toBe('decimal');
      expect(bound(app, MAX).getAttribute('inputmode')).toBe('decimal');
    });

    it('sends both bounds with a point, from the first page, and keeps them in the URL', async () => {
      const app = await openGrades([PARCIAL], ADMIN, '/notas?pagina=2', 11);

      typeInto(bound(app, MIN), '2,5');
      typeInto(bound(app, MAX), '4');

      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(
        `${URL}?pagina=1&tamanioPagina=10&valorMin=2.5&valorMax=4`,
      );
      answer(app, request, pageOf([PARCIAL]));
      await app.settle();
      expect(app.router.url).toBe('/notas?valorMin=2.5&valorMax=4');
      expect(bound(app, MIN).value).toBe('2.5');
    });

    it('lists who is failing with only a maximum, and drops it when it is erased', async () => {
      const app = await openGrades();

      typeInto(bound(app, MAX), '2.99');
      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(`${URL}?pagina=1&tamanioPagina=10&valorMax=2.99`);
      answer(app, request, pageOf([LOW]));
      await app.settle();

      typeInto(bound(app, MAX), '');
      const all = await nextList(app, URL);
      expect(all.request.urlWithParams).toBe(`${URL}?pagina=1&tamanioPagina=10`);
      answer(app, all, pageOf([PARCIAL, LOW]));
      await app.settle();
    });

    it('does not rewrite a number that is still being typed', async () => {
      const app = await openGrades();

      typeInto(bound(app, MIN), '3.');
      answer(app, await nextList(app, URL), pageOf([PARCIAL]));
      await app.settle();

      expect(bound(app, MIN).value).toBe('3.');
    });

    it.each(['5.01', '-1', '3.999', 'abc', '.'])(
      'explains that %s is not a value and asks for nothing',
      async (typed) => {
        const app = await openGrades();

        typeInto(bound(app, MIN), typed);
        await pause(app);

        expect(rangeError(app)).toBe(VALUE_MESSAGE);
        expect(bound(app, MIN).getAttribute('aria-invalid')).toBe('true');
        expect(bound(app, MAX).getAttribute('aria-invalid')).toBe('false');
        app.http.expectNone((request) => request.url === URL);
      },
    );

    it('asks for nothing while the minimum is above the maximum', async () => {
      const app = await openGrades([PARCIAL], ADMIN, '/notas?valorMax=3');

      typeInto(bound(app, MIN), '4');
      await pause(app);

      expect(rangeError(app)).toBe(ORDER_MESSAGE);
      app.http.expectNone((request) => request.url === URL);

      typeInto(bound(app, MAX), '4.5');
      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(
        `${URL}?pagina=1&tamanioPagina=10&valorMin=4&valorMax=4.5`,
      );
      answer(app, request, pageOf([PARCIAL]));
      await app.settle();
      expect(rangeError(app)).toBeUndefined();
    });

    it('a reload restores the bounds', async () => {
      const app = await visit('/notas?valorMin=1&valorMax=2.99');

      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(
        `${URL}?pagina=1&tamanioPagina=10&valorMin=1&valorMax=2.99`,
      );
      answer(app, request, pageOf([LOW]));
      await app.settle();
      expect(bound(app, MIN).value).toBe('1');
      expect(bound(app, MAX).value).toBe('2.99');
    });

    it.each([
      ['valorMin=abc&valorMax=9', ''],
      ['valorMin=4&valorMax=3', ''],
      ['valorMin=2,5&valorMax=abc', 'valorMin=2.5'],
    ])('keeps only what is valid of %s in the URL', async (typed, kept) => {
      const app = await visit(`/notas?${typed}`);

      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(
        `${URL}?pagina=1&tamanioPagina=10${kept && `&${kept}`}`,
      );
      answer(app, request, pageOf([PARCIAL]));
      await app.settle();
      expect(app.router.url).toBe(kept ? `/notas?${kept}` : '/notas');
    });

    it('clearing the filters empties the bounds, also one that was never applied', async () => {
      const app = await openGrades([PARCIAL], ADMIN, '/notas?valorMin=3');
      typeInto(bound(app, MAX), '2');
      await pause(app);
      expect(rangeError(app)).toBe(ORDER_MESSAGE);

      buttonNamed(app.page, 'Limpiar filtros').click();

      const request = await nextList(app, URL);
      expect(request.request.urlWithParams).toBe(`${URL}?pagina=1&tamanioPagina=10`);
      answer(app, request, pageOf([PARCIAL, LOW]));
      await app.settle();
      expect(bound(app, MIN).value).toBe('');
      expect(bound(app, MAX).value).toBe('');
      expect(rangeError(app)).toBeUndefined();
    });

    it('clearing right after typing does not apply what was typed', async () => {
      const app = await openGrades();

      typeInto(bound(app, MIN), '3');
      buttonNamed(app.page, 'Limpiar filtros').click();
      await pause(app);

      expect(bound(app, MIN).value).toBe('');
      app.http.expectNone((request) => request.url === URL);
    });
  });

  describe('HU-NOT-02', () => {
    it('E1 a teacher creates a grade without choosing a teacher', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);
      expect(dialogTitle(app)).toBe('Nueva nota');
      expect(() => field(app, 'Profesor')).toThrow();

      await fill(app, '  Parcial 1 ', '4,00');
      await submit(app);

      const request = await write(app, 'POST', URL);
      expect(request.request.body).toEqual({ nombre: 'Parcial 1', idEstudiante: 1, valor: 4 });
      answer(app, request, PARCIAL, 201);
      await answerList(app, URL, pageOf([PARCIAL]));
      expect(alerts(app, 'success')).toEqual(['Nota creada correctamente.']);
      expect(dialog(app)).toBeNull();
    });

    it('the administrator also chooses the teacher', async () => {
      const app = await openGrades();
      await openNew(app);

      await fill(app, 'Parcial 1', '3.5', true);
      await submit(app);

      const request = await write(app, 'POST', URL);
      expect(request.request.body).toEqual({
        nombre: 'Parcial 1',
        idEstudiante: 1,
        idProfesor: 1,
        valor: 3.5,
      });
      answer(app, request, PARCIAL, 201);
      await answerList(app, URL, pageOf([PARCIAL]));
    });

    it('shows every error of an empty form and sends nothing', async () => {
      const app = await openGrades();
      await openNew(app);

      await submit(app);

      expect(errorOf(app, 'Nombre de la nota')).toBe(NAME_MESSAGE);
      expect(errorOf(app, 'Estudiante')).toBe(STUDENT_MESSAGE);
      expect(errorOf(app, 'Profesor')).toBe(TEACHER_MESSAGE);
      expect(errorOf(app, 'Valor (0.00 a 5.00)')).toBe(VALUE_MESSAGE);
      noWrites(app);
    });

    it('E2 rejects a value out of range or with three decimals without sending it', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);
      await fill(app, 'Parcial 1', '5.50');

      for (const value of ['5.50', '5,01', '-1', '3.999', 'abc', '1.2.3', '4,5,0', ' ']) {
        typeInto(input(app, 'Valor (0.00 a 5.00)'), value);
        await submit(app);

        expect(errorOf(app, 'Valor (0.00 a 5.00)'), value).toBe(VALUE_MESSAGE);
      }
      noWrites(app);
    });

    it.each([
      ['0', 0],
      ['0,00', 0],
      ['5.00', 5],
      ['5', 5],
      ['2,75', 2.75],
      ['.5', 0.5],
    ])('accepts the value %s', async (typed, sent) => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);
      await fill(app, 'Parcial 1', typed);

      await submit(app);

      const request = await write(app, 'POST', URL);
      expect(request.request.body.valor).toBe(sent);
      answer(app, request, PARCIAL, 201);
      await answerList(app, URL, pageOf([PARCIAL]));
    });

    it('shows a point where a comma is typed', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);

      typeInto(input(app, 'Valor (0.00 a 5.00)'), '3,5');

      expect(input(app, 'Valor (0.00 a 5.00)').value).toBe('3.5');
      expect(input(app, 'Valor (0.00 a 5.00)').getAttribute('inputmode')).toBe('decimal');
    });

    it('a text typed in a selector without picking an option counts as empty', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);
      await fill(app, 'Parcial 1', '4');

      typeInto(input(app, 'Estudiante'), 'Carl');
      await answerList(app, STUDENTS, pageOf([CARLOS]));
      await submit(app);

      expect(errorOf(app, 'Estudiante')).toBe(STUDENT_MESSAGE);
      expect(input(app, 'Estudiante').value).toBe('Carl');
      noWrites(app);
    });

    it('says when a selector finds nothing', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);

      await suggest(app, field(app, 'Estudiante'), STUDENTS, []);

      await vi.waitFor(() => {
        app.fixture.detectChanges();
        expect(document.querySelector('.p-autocomplete-overlay')!.textContent).toContain(
          'Sin resultados',
        );
      });
      expect(optionNames()).not.toContain('Carlos Ruiz');
    });

    it('picking an option with Enter does not also save the form', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);
      await fill(app, 'Parcial 1', '4');
      const student = input(app, 'Estudiante');
      typeInto(student, 'Ele');
      await answerList(app, STUDENTS, pageOf([{ id: 2, nombre: 'Elena Ríos' }]));
      await shownOption(app, 'Elena Ríos');

      await press(app, student, 'ArrowDown');
      await press(app, student, 'Enter');

      noWrites(app);
      expect(student.value).toBe('Elena Ríos');
      await expectListClosed(app, 'Estudiante');
    });

    it('Enter in a selector with its list closed saves the form', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);
      await fill(app, 'Parcial 1', '4');

      // Not through `press`: that would wait for the request the key is expected to send.
      input(app, 'Estudiante').dispatchEvent(
        new KeyboardEvent('keydown', { key: 'Enter', code: 'Enter', bubbles: true }),
      );
      app.fixture.detectChanges();

      const request = await write(app, 'POST', URL);
      answer(app, request, PARCIAL, 201);
      await answerList(app, URL, pageOf([PARCIAL]));
    });

    it('Escape in a selector with its list closed closes the dialog', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);

      await press(app, input(app, 'Estudiante'), 'Escape');

      await vi.waitFor(() => expect(dialog(app)).toBeNull());
    });

    it('Escape in a selector asks before discarding what was written', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);
      typeInto(input(app, 'Nombre de la nota'), 'Parcial 1');
      await app.settle();

      await press(app, input(app, 'Estudiante'), 'Escape');

      expect(confirmation().textContent).toContain('Hay cambios sin guardar.');
      expect(dialog(app)).not.toBeNull();
    });

    it('the first Escape on an open list only closes the list', async () => {
      const app = await openGrades([LOW], TEACHER);
      await openNew(app);
      const student = input(app, 'Estudiante');
      await suggest(app, field(app, 'Estudiante'), STUDENTS, [CARLOS]);
      await shownOption(app, 'Carlos Ruiz');
      expect(listOpen(app, 'Estudiante')).toBe(true);

      await press(app, student, 'Escape');
      await expectListClosed(app, 'Estudiante');
      expect(dialog(app)).not.toBeNull();

      await press(app, student, 'Escape');
      await vi.waitFor(() => expect(dialog(app)).toBeNull());
    });

    it('shows a new grade first, whatever the list was sorted by', async () => {
      const app = await openGrades(
        [LOW],
        TEACHER,
        '/notas?pagina=2&ordenarPor=estudiante&direccion=asc',
        11,
      );
      await openNew(app);
      await fill(app, 'Parcial 1', '4');
      await submit(app);
      answer(app, await write(app, 'POST', URL), PARCIAL, 201);

      const list = await nextList(app, URL);

      expect(list.request.urlWithParams).toBe(
        `${URL}?pagina=1&tamanioPagina=10&busqueda=Parcial%201`,
      );
      answer(app, list, pageOf([PARCIAL]));
      await app.settle();
    });

    it('E3 a duplicate is announced with its reason and the form stays open', async () => {
      const app = await openGrades([PARCIAL], TEACHER);
      await openNew(app);
      await fill(app, 'Parcial 1', '4');
      await submit(app);
      const detail = 'Ya existe la nota "Parcial 1" para este estudiante y profesor.';

      answer(app, await write(app, 'POST', URL), { detail }, 409);
      await app.settle();

      expect(alerts(app, 'error')).toEqual([detail]);
      expect(dialog(app)).not.toBeNull();
      expect(input(app, 'Estudiante').value).toBe('Carlos Ruiz');
    });

    it('a student deleted meanwhile is reported under its field', async () => {
      const app = await openGrades([PARCIAL], TEACHER);
      await openNew(app);
      await fill(app, 'Parcial 1', '4');
      await submit(app);

      answer(
        app,
        await write(app, 'POST', URL),
        { errors: { idEstudiante: [STUDENT_MESSAGE] } },
        400,
      );
      await app.settle();

      expect(errorOf(app, 'Estudiante')).toBe(STUDENT_MESSAGE);
    });

    it('editing starts with what the grade has and replaces it', async () => {
      const app = await openGrades([PARCIAL]);
      await openEdit(app, 'Parcial 1 · Carlos Ruiz');
      await app.settle();

      expect(dialogTitle(app)).toBe('Editar nota');
      expect(input(app, 'Nombre de la nota').value).toBe('Parcial 1');
      expect(input(app, 'Estudiante').value).toBe('Carlos Ruiz');
      expect(input(app, 'Profesor').value).toBe('Ana Torres');
      expect(input(app, 'Valor (0.00 a 5.00)').value).toBe('4.00');
      typeInto(input(app, 'Valor (0.00 a 5.00)'), '4,5');
      await submit(app);

      const request = await write(app, 'PUT', `${URL}/7`);
      expect(request.request.body).toEqual({
        nombre: 'Parcial 1',
        idEstudiante: 1,
        idProfesor: 1,
        valor: 4.5,
      });
      answer(app, request, { ...PARCIAL, valor: 4.5 });
      await answerList(app, URL, pageOf([{ ...PARCIAL, valor: 4.5 }]));
      expect(alerts(app, 'success')).toEqual(['Nota actualizada correctamente.']);
    });

    it('a teacher edits their grade without sending a teacher', async () => {
      const app = await openGrades([PARCIAL], TEACHER);
      await openEdit(app, 'Parcial 1 · Carlos Ruiz');
      await app.settle();
      await submit(app);

      const request = await write(app, 'PUT', `${URL}/7`);
      expect(request.request.body).toEqual({ nombre: 'Parcial 1', idEstudiante: 1, valor: 4 });
      answer(app, request, PARCIAL);
      await answerList(app, URL, pageOf([PARCIAL]));
    });

    it('a grade that no longer exists closes the form and reads the list again', async () => {
      const app = await openGrades([PARCIAL]);
      await openEdit(app, 'Parcial 1 · Carlos Ruiz');
      await app.settle();
      await submit(app);

      answer(app, await write(app, 'PUT', `${URL}/7`), {}, 404);
      await answerList(app, URL, pageOf([]));

      expect(dialog(app)).toBeNull();
      expect(alerts(app, 'error')).toEqual(['El registro ya no existe.']);
    });

    it('E4 deletes after a confirmation that names the grade', async () => {
      const app = await openGrades([PARCIAL], TEACHER);

      app.page.querySelector<HTMLButtonElement>('[aria-label^="Eliminar Parcial 1"]')!.click();
      await app.settle();
      expect(confirmation().textContent).toContain(
        '¿Desea eliminar la nota "Parcial 1" de Carlos Ruiz?',
      );
      noWrites(app);
      buttonNamed(confirmation(), 'Eliminar').click();

      answer(app, await write(app, 'DELETE', `${URL}/7`), null, 204);
      await answerList(app, URL, pageOf([]));
      expect(alerts(app, 'success')).toEqual(['Nota eliminada correctamente.']);
      expect(app.page.querySelector('tbody')).toBeNull();
    });

    it('a forbidden deletion changes nothing on screen', async () => {
      const app = await openGrades([PARCIAL], TEACHER);
      await confirmDeletion(app, 'Parcial 1 · Carlos Ruiz');

      answer(app, await write(app, 'DELETE', `${URL}/7`), {}, 403);
      await app.settle();

      expect(alerts(app, 'error')).toEqual([FORBIDDEN_MESSAGE]);
      expect(rows(app)).toEqual(['Parcial 1']);
    });
  });
});
