import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import {
  ADMIN,
  AppHarness,
  buttonNamed,
  fakeListLayout,
  preloadLazyPages,
  restoreListLayout,
  typeInto,
} from '../../../testing';
import {
  alerts,
  answer,
  answerList,
  confirmation,
  dialog,
  dialogTitle,
  nextList,
  noWrites,
  openEdit,
  pageOf,
  rowButton,
  rows,
  text,
  visit,
  write,
} from '../people/people.testing';

const URL = '/api/usuarios';
const TEACHERS = '/api/profesores';
const EMAIL_MESSAGE = 'Ingrese un correo válido.';
const PASSWORD_MESSAGE = 'La contraseña debe tener entre 8 y 64 caracteres, con letras y números.';
const ROLE_MESSAGE = 'Seleccione un rol.';
const TEACHER_MESSAGE = 'Seleccione el profesor vinculado.';
const DUPLICATE_MESSAGE = 'El correo ya está registrado.';

const ME = {
  id: 1,
  nombre: '',
  correo: 'admin@colegio.edu.co',
  rol: 'Administrador',
  idProfesor: null,
  nombreProfesor: null,
  activo: true,
};
const ANA = {
  ...ME,
  id: 2,
  correo: 'ana@colegio.edu.co',
  rol: 'Profesor',
  idProfesor: 1,
  nombreProfesor: 'Ana Torres',
};
const OFF = { ...ANA, id: 3, correo: 'luis@colegio.edu.co', idProfesor: 2, activo: false };
const MARTA = { id: 9, nombre: 'Marta Gil' };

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

async function openUsers(items = [ME, ANA, OFF]) {
  const app = await visit('/usuarios', ADMIN);
  await answerList(app, URL, pageOf(items));
  return app;
}

const headers = (app: AppHarness) =>
  Array.from(app.page.querySelectorAll('th'), (th) => th.textContent!.trim());

const tags = (app: AppHarness) =>
  Array.from(app.page.querySelectorAll('tbody .p-tag'), (tag) => tag.textContent!.trim());

/** The form on screen: the step of the wizard, or the one of the edit dialog. */
const shownForm = (app: AppHarness) =>
  dialog(app)!.querySelector<HTMLElement>('app-dynamic-form:not(.step[hidden] *)')!;

const fieldLabels = (app: AppHarness) =>
  Array.from(shownForm(app).querySelectorAll('app-form-field label'), (label) =>
    label.textContent!.replace('*', '').trim(),
  );

const field = (app: AppHarness, label: string) => {
  const found = Array.from(shownForm(app).querySelectorAll<HTMLElement>('app-form-field')).find(
    (element) => element.querySelector('label')!.textContent!.replace('*', '').trim() === label,
  );
  if (!found) throw new Error(`There is no field named "${label}"`);
  return found;
};
const input = (app: AppHarness, label: string) => field(app, label).querySelector('input')!;
const errorOf = (app: AppHarness, label: string) =>
  field(app, label).querySelector('.error')?.textContent?.trim();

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

/** Clicks an option once its panel has started to enter; acting sooner leaves it open. */
async function pick(app: AppHarness, selector: string, name: string) {
  const find = () =>
    vi.waitFor(() => {
      app.fixture.detectChanges();
      const found = Array.from(document.querySelectorAll<HTMLElement>(selector)).find(
        (element) => element.textContent!.trim() === name,
      );
      expect(found).toBeDefined();
      return found!;
    });
  await unhidden((await find()).closest<HTMLElement>('p-motion')!);
  (await find()).click();
  app.fixture.detectChanges();
  await app.settle();
}

async function chooseRole(app: AppHarness, role: string) {
  field(app, 'Rol').querySelector<HTMLElement>('[role="combobox"]')!.click();
  app.fixture.detectChanges();
  await pick(app, '.p-select-option', role);
}

/** Opens the teacher selector and answers its query. */
async function openTeachers(app: AppHarness, items = [MARTA]) {
  field(app, 'Profesor vinculado')
    .querySelector<HTMLButtonElement>('button.p-autocomplete-dropdown')!
    .click();
  const request = await nextList(app, TEACHERS);
  answer(app, request, pageOf(items));
  await app.settle();
  return request;
}

async function chooseTeacher(app: AppHarness) {
  await openTeachers(app);
  await pick(app, '.p-autocomplete-option', MARTA.nombre);
}

async function press(app: AppHarness, name: string) {
  buttonNamed(dialog(app)!, name).click();
  app.fixture.detectChanges();
  await app.settle();
}

async function openNew(app: AppHarness) {
  buttonNamed(app.page, 'Nuevo usuario').click();
  await app.settle();
}

async function fillAccount(app: AppHarness, email = 'marta@colegio.edu.co') {
  typeInto(input(app, 'Correo'), email);
  typeInto(input(app, 'Contraseña'), 'Clave1234');
  await press(app, 'Siguiente');
}

const review = (app: AppHarness) =>
  dialog(app)!.querySelector('.review')!.textContent!.replace(/\s+/g, ' ');

async function ask(app: AppHarness, label: string) {
  rowButton(app, label).click();
  await app.settle();
}

async function accept(app: AppHarness, button: string) {
  buttonNamed(confirmation(), button).click();
  app.fixture.detectChanges();
}

describe('users page', () => {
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
    document
      .querySelectorAll('.p-autocomplete-overlay, .p-select-overlay')
      .forEach((overlay) => overlay.remove());
  });

  describe('HU-USU-01', () => {
    it('lists email, role, teacher and status', async () => {
      const app = await openUsers();

      expect(app.page.querySelector('h1')!.textContent).toContain('Usuarios');
      expect(headers(app)).toEqual(['Correo', 'Rol', 'Profesor', 'Estado', 'Acciones']);
      expect(rows(app)).toEqual([ME.correo, ANA.correo, OFF.correo]);
      expect(tags(app)).toEqual(['Activo', 'Activo', 'Inactivo']);
      expect(text(app)).toContain('Ana Torres');
    });

    it('E2 offers no deactivation on the own row, and activation on inactive ones', async () => {
      const app = await openUsers();

      expect(rowButton(app, `Editar ${ME.correo}`)).not.toBeNull();
      expect(rowButton(app, `Desactivar ${ME.correo}`)).toBeNull();
      expect(rowButton(app, `Desactivar ${ANA.correo}`)).not.toBeNull();
      expect(rowButton(app, `Activar ${ANA.correo}`)).toBeNull();
      expect(rowButton(app, `Activar ${OFF.correo}`)).not.toBeNull();
    });

    it('E1 deactivates after confirming and shows the new status', async () => {
      const app = await openUsers([ME, ANA]);

      await ask(app, `Desactivar ${ANA.correo}`);
      expect(confirmation().textContent).toContain(
        `¿Desea desactivar a "${ANA.correo}"? No podrá ingresar.`,
      );
      await accept(app, 'Desactivar');
      const request = await write(app, 'PATCH', `${URL}/2/estado`);
      expect(request.request.body).toEqual({ activo: false });
      answer(app, request, null, 204);
      await answerList(app, URL, pageOf([ME, { ...ANA, activo: false }]));

      expect(alerts(app, 'success')).toEqual(['Usuario desactivado correctamente.']);
      expect(tags(app)).toEqual(['Activo', 'Inactivo']);
    });

    it('activates after confirming', async () => {
      const app = await openUsers([ME, OFF]);

      await ask(app, `Activar ${OFF.correo}`);
      expect(confirmation().textContent).toContain(`¿Desea activar a "${OFF.correo}"?`);
      await accept(app, 'Activar');
      const request = await write(app, 'PATCH', `${URL}/3/estado`);
      expect(request.request.body).toEqual({ activo: true });
      answer(app, request, null, 204);
      await answerList(app, URL, pageOf([ME, { ...OFF, activo: true }]));

      expect(alerts(app, 'success')).toEqual(['Usuario activado correctamente.']);
    });

    it('writes nothing when the confirmation is rejected', async () => {
      const app = await openUsers([ME, ANA]);

      await ask(app, `Desactivar ${ANA.correo}`);
      await accept(app, 'Cancelar');
      await app.settle();

      noWrites(app);
    });

    it('reads the list again when the change is refused', async () => {
      const app = await openUsers([ME, ANA]);

      await ask(app, `Desactivar ${ANA.correo}`);
      await accept(app, 'Desactivar');
      answer(
        app,
        await write(app, 'PATCH', `${URL}/2/estado`),
        { detail: 'Debe quedar al menos un administrador activo.' },
        409,
      );
      await answerList(app, URL, pageOf([ME]));

      expect(alerts(app, 'error')).toEqual(['Debe quedar al menos un administrador activo.']);
      expect(rows(app)).toEqual([ME.correo]);
    });

    it('shows the status on a phone card too', async () => {
      screenWidth(360);

      const app = await openUsers([ANA]);

      app.page.querySelector<HTMLElement>('p-accordion-header')!.click();
      await app.settle();
      expect(app.page.querySelector('dl .p-tag')!.textContent!.trim()).toBe('Activo');
      expect(buttonNamed(app.page, 'Desactivar')).toBeDefined();
    });
  });

  describe('HU-USU-02', () => {
    it('E4 keeps the account step while the email or the password are wrong', async () => {
      const app = await openUsers();
      await openNew(app);
      expect(dialogTitle(app)).toBe('Nuevo usuario');

      typeInto(input(app, 'Correo'), 'sin-arroba');
      typeInto(input(app, 'Contraseña'), 'abcdefgh');
      await press(app, 'Siguiente');

      expect(errorOf(app, 'Correo')).toBe(EMAIL_MESSAGE);
      expect(errorOf(app, 'Contraseña')).toBe(PASSWORD_MESSAGE);
    });

    it('E2 asks for the role, and for the teacher only when the role is Profesor', async () => {
      const app = await openUsers();
      await openNew(app);
      await fillAccount(app);

      await press(app, 'Siguiente');
      expect(errorOf(app, 'Rol')).toBe(ROLE_MESSAGE);
      expect(fieldLabels(app)).toEqual(['Rol']);

      await chooseRole(app, 'Profesor');
      await press(app, 'Siguiente');

      expect(errorOf(app, 'Profesor vinculado')).toBe(TEACHER_MESSAGE);
    });

    it('offers only teachers without a user, and says when there is none', async () => {
      const app = await openUsers();
      await openNew(app);
      await fillAccount(app);
      await chooseRole(app, 'Profesor');

      const request = await openTeachers(app, []);

      expect(request.request.params.get('sinUsuario')).toBe('true');
      await vi.waitFor(() => {
        app.fixture.detectChanges();
        expect(document.querySelector('.p-autocomplete-overlay')!.textContent).toContain(
          'No hay profesores disponibles.',
        );
      });
    });

    it('E1 creates a teacher account after a review without the password', async () => {
      const app = await openUsers();
      await openNew(app);
      await fillAccount(app);
      await chooseRole(app, 'Profesor');
      await chooseTeacher(app);
      await press(app, 'Siguiente');

      expect(review(app)).toContain('marta@colegio.edu.co');
      expect(review(app)).toContain('Marta Gil');
      expect(review(app)).not.toContain('Clave1234');
      expect(review(app)).not.toContain('Contraseña');
      await press(app, 'Guardar');
      const request = await write(app, 'POST', URL);
      expect(request.request.body).toEqual({
        correo: 'marta@colegio.edu.co',
        contrasena: 'Clave1234',
        rol: 'Profesor',
        idProfesor: 9,
      });
      const saved = { ...ANA, id: 4, correo: 'marta@colegio.edu.co', nombreProfesor: 'Marta Gil' };
      answer(app, request, saved, 201);
      const list = await nextList(app, URL);
      expect(list.request.params.get('busqueda')).toBe('marta@colegio.edu.co');
      answer(app, list, pageOf([saved]));
      await app.settle();

      expect(alerts(app, 'success')).toEqual(['Usuario creado correctamente.']);
      expect(text(app)).toContain('Marta Gil');
      expect(dialog(app)).toBeNull();
    });

    it('sends no teacher when the role ends up being Administrador', async () => {
      const app = await openUsers();
      await openNew(app);
      await fillAccount(app);
      await chooseRole(app, 'Profesor');
      await chooseTeacher(app);
      await chooseRole(app, 'Administrador');
      await press(app, 'Siguiente');

      expect(review(app)).not.toContain('Marta Gil');
      expect(review(app)).not.toContain('Profesor vinculado');
      await press(app, 'Guardar');
      const request = await write(app, 'POST', URL);
      expect(request.request.body.idProfesor).toBeNull();
      answer(app, request, { ...ME, id: 4, correo: 'marta@colegio.edu.co' }, 201);
      await answerList(app, URL, pageOf([ME]));
    });

    it('E3 reports a repeated email and keeps what was written', async () => {
      const app = await openUsers();
      await openNew(app);
      await fillAccount(app, ANA.correo);
      await chooseRole(app, 'Administrador');
      await press(app, 'Siguiente');
      await press(app, 'Guardar');

      answer(app, await write(app, 'POST', URL), { detail: DUPLICATE_MESSAGE }, 409);
      await app.settle();

      expect(alerts(app, 'error')).toEqual([DUPLICATE_MESSAGE]);
      expect(review(app)).toContain(ANA.correo);
      await press(app, 'Atrás');
      await press(app, 'Atrás');
      expect(input(app, 'Correo').value).toBe(ANA.correo);
      expect(input(app, 'Contraseña').value).toBe('Clave1234');
    });

    it('edits in one step, keeping the password when left empty', async () => {
      const app = await openUsers();
      await openEdit(app, ANA.correo);

      expect(dialogTitle(app)).toBe('Editar usuario');
      expect(input(app, 'Correo').value).toBe(ANA.correo);
      expect(input(app, 'Contraseña').value).toBe('');
      expect(input(app, 'Profesor vinculado').value).toBe('Ana Torres');
      await press(app, 'Guardar');
      const request = await write(app, 'PUT', `${URL}/2`);
      expect(request.request.body).toEqual({
        correo: ANA.correo,
        contrasena: '',
        rol: 'Profesor',
        idProfesor: 1,
      });
      answer(app, request, ANA);
      await answerList(app, URL, pageOf([ME, ANA, OFF]));

      expect(alerts(app, 'success')).toEqual(['Usuario actualizado correctamente.']);
    });

    it('drops the link when a teacher becomes administrator', async () => {
      const app = await openUsers();
      await openEdit(app, ANA.correo);

      await chooseRole(app, 'Administrador');

      expect(fieldLabels(app)).toEqual(['Correo', 'Contraseña', 'Rol']);
      await press(app, 'Guardar');
      const request = await write(app, 'PUT', `${URL}/2`);
      expect(request.request.body.idProfesor).toBeNull();
      answer(app, request, { ...ANA, rol: 'Administrador', idProfesor: null });
      await answerList(app, URL, pageOf([ME, ANA, OFF]));
    });

    it('does not let the own role be changed, and keeps the header email current', async () => {
      const app = await openUsers();
      await openEdit(app, ME.correo);

      expect(field(app, 'Rol').textContent).toContain('No puede modificar su propio rol.');
      expect(
        field(app, 'Rol').querySelector('[role="combobox"]')!.getAttribute('aria-disabled'),
      ).toBe('true');
      typeInto(input(app, 'Correo'), 'jefe@colegio.edu.co');
      await press(app, 'Guardar');
      const request = await write(app, 'PUT', `${URL}/1`);
      expect(request.request.body.rol).toBe('Administrador');
      const saved = { ...ME, correo: 'jefe@colegio.edu.co' };
      answer(app, request, saved);
      await answerList(app, URL, pageOf([saved, ANA]));

      expect(text(app)).toContain('jefe@colegio.edu.co (Administrador)');
    });

    it('enables the role again for another account', async () => {
      const app = await openUsers();
      await openEdit(app, ME.correo);
      await press(app, 'Cancelar');

      await openEdit(app, ANA.correo);

      expect(
        field(app, 'Rol').querySelector('[role="combobox"]')!.getAttribute('aria-disabled'),
      ).not.toBe('true');
    });
  });
});
