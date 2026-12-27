import { HttpClient } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';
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

const BAD_CREDENTIALS = 'Correo o contraseña incorrectos.';
const TOO_MANY = 'Demasiados intentos. Espere un minuto e intente de nuevo.';
const UNEXPECTED = 'No fue posible completar la operación. Intente de nuevo.';
const EXPIRED = 'Su sesión expiró. Ingrese nuevamente.';

const SESSION = { expiraEn: '2026-12-27T12:00:00Z', usuario: ADMIN };

const field = (page: HTMLElement, type: 'email' | 'password') =>
  page.querySelector<HTMLInputElement>(
    `input[autocomplete="${type === 'email' ? 'username' : 'current-password'}"]`,
  )!;

const submit = (page: HTMLElement) => buttonNamed(page, 'Ingresar');

async function openLogin() {
  const app = await startApp();
  await app.open('/iniciar-sesion', null);
  return app;
}

/** Fills the form, sends it and returns the request, without answering it. */
async function signIn(app: AppHarness, correo = 'admin@colegio.edu.co', contrasena = 'Clave123') {
  typeInto(field(app.page, 'email'), correo);
  typeInto(field(app.page, 'password'), contrasena);
  submit(app.page).click();
  app.fixture.detectChanges();
  return app.nextRequest('/api/auth/login');
}

async function reject(status: number, body: object | null) {
  const app = await openLogin();
  (await signIn(app)).flush(body, { status, statusText: 'Error' });
  await app.settle();
  return app;
}

beforeAll(preloadLazyPages, 30_000);

describe('HU-AUT-01 · sign in', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('HU-AUT-01 · E1 enters the dashboard with the menu of the role', async () => {
    const app = await openLogin();

    const request = await signIn(app, '  admin@colegio.edu.co  ');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      correo: 'admin@colegio.edu.co',
      contrasena: 'Clave123',
    });
    expect(request.request.headers.get('X-Requested-With')).toBe('XMLHttpRequest');
    request.flush(SESSION);
    await app.settle();

    expect(app.router.url).toBe('/panel');
    expect(app.page.querySelector('nav')!.textContent).toContain('Usuarios');
  });

  it('HU-AUT-01 · E2 rejects a disabled user with the credentials message, without redirecting', async () => {
    const app = await reject(401, { detail: BAD_CREDENTIALS });

    expect(app.router.url).toBe('/iniciar-sesion');
    expect(app.page.textContent).toContain(BAD_CREDENTIALS);
    expect(app.page.textContent).not.toContain(EXPIRED);
  });

  it('HU-AUT-01 · E3 explains that there were too many attempts', async () => {
    const app = await reject(429, { detail: TOO_MANY });

    expect(app.page.textContent).toContain(TOO_MANY);
  });

  it.each([413, 500])('reports a %i as a failed operation', async (status) => {
    const app = await reject(status, null);

    expect(app.page.textContent).toContain(UNEXPECTED);
    expect(app.page.textContent!.split(UNEXPECTED)).toHaveLength(2);
  });

  it('puts the errors of a 400 under their fields', async () => {
    const app = await reject(400, {
      errors: { correo: ['El correo es muy largo.'], contrasena: ['La contraseña es muy larga.'] },
    });

    expect(app.page.textContent).toContain('El correo es muy largo.');
    expect(app.page.textContent).toContain('La contraseña es muy larga.');
  });

  it('removes the previous error while trying again', async () => {
    const app = await reject(401, null);

    const request = await signIn(app);

    expect(app.page.textContent).not.toContain(BAD_CREDENTIALS);
    request.flush(SESSION);
    await app.settle();
  });

  it('asks for both fields and sends nothing', async () => {
    const app = await openLogin();

    submit(app.page).click();
    await app.settle();

    expect(app.page.textContent).toContain('Ingrese un correo válido.');
    expect(app.page.textContent).toContain('Ingrese su contraseña.');
    app.http.expectNone('/api/auth/login');
  });

  it('rejects an address that is not an email', async () => {
    const app = await openLogin();
    typeInto(field(app.page, 'email'), 'admin');
    typeInto(field(app.page, 'password'), 'Clave123');

    submit(app.page).click();
    await app.settle();

    expect(app.page.textContent).toContain('Ingrese un correo válido.');
    app.http.expectNone('/api/auth/login');
  });

  it('limits the fields to the lengths the API accepts', async () => {
    const app = await openLogin();

    expect(field(app.page, 'email').maxLength).toBe(254);
    expect(field(app.page, 'password').maxLength).toBe(64);
  });

  it('submits with Enter, through a submit button inside the form', async () => {
    const app = await openLogin();

    expect(submit(app.page).type).toBe('submit');
    expect(submit(app.page).closest('form')).not.toBeNull();
  });

  it('blocks the button while signing in and sends a single request', async () => {
    const app = await openLogin();
    const request = await signIn(app);
    app.fixture.detectChanges();

    const button = app.page.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    expect(button.disabled).toBe(true);
    app.page.querySelector('form')!.requestSubmit();
    app.fixture.detectChanges();

    request.flush(SESSION);
    await app.settle();
  });

  it('takes a signed-in user from /iniciar-sesion to the dashboard', async () => {
    const app = await startApp();

    await app.open('/iniciar-sesion', TEACHER);

    expect(app.router.url).toBe('/panel');
  });

  it('shows the form when the session cannot be checked', async () => {
    const app = await startApp();
    const navigation = app.router.navigateByUrl('/iniciar-sesion');
    (await app.nextRequest('/api/auth/me')).flush(null, { status: 500, statusText: 'Error' });
    await navigation;
    await app.settle();

    expect(app.router.url).toBe('/iniciar-sesion');
    expect(submit(app.page)).toBeDefined();
  });

  it('dismisses the expired session notice once signed in again', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);
    TestBed.inject(HttpClient)
      .get('/api/notas')
      .subscribe({ error: () => undefined });
    (await app.nextRequest('/api/notas')).flush(null, { status: 401, statusText: 'Unauthorized' });
    await app.settle();
    expect(app.page.textContent).toContain(EXPIRED);

    (await signIn(app)).flush(SESSION);
    await app.settle();

    await vi.waitFor(() => expect(app.page.textContent).not.toContain(EXPIRED));
  });
});

describe('HU-AUT-01 · sign out', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  async function signOut() {
    const app = await startApp();
    await app.open('/panel', ADMIN);
    const button = app.page.querySelector<HTMLButtonElement>('button[aria-label="Salir"]')!;
    button.click();
    const request = await app.nextRequest('/api/auth/logout');
    return { app, button, request };
  }

  it('closes the session on the server and shows no data afterwards', async () => {
    const { app, request } = await signOut();
    expect(request.request.method).toBe('POST');

    request.flush(null, { status: 204, statusText: 'No Content' });
    await app.settle();
    expect(app.router.url).toBe('/iniciar-sesion');
    expect(app.page.querySelector('nav')).toBeNull();

    // What the Back button does.
    await app.open('/panel');

    expect(app.router.url).toBe('/iniciar-sesion');
    expect(app.page.textContent).not.toContain(ADMIN.correo);
  });

  it('keeps the tab title of the sign-in screen after going Back', async () => {
    const { app, request } = await signOut();
    request.flush(null, { status: 204, statusText: 'No Content' });
    await app.settle();

    // The browser restores the title stored in the history entry before the router runs.
    document.title = 'Panel · Gestión académica';
    await app.open('/panel');

    expect(document.title).toBe('Iniciar sesión · Gestión académica');
  });

  it('reports a network failure and keeps the session open', async () => {
    const { app, request } = await signOut();

    request.error(new ProgressEvent('error'));
    await app.settle();

    expect(app.router.url).toBe('/panel');
    expect(app.page.textContent).toContain(UNEXPECTED);
    expect(app.page.textContent).toContain(ADMIN.correo);
  });

  it('sends a single request when Salir is pressed twice, and allows retrying', async () => {
    const { app, button, request } = await signOut();
    button.click();
    request.error(new ProgressEvent('error'));
    await app.settle();

    button.click();

    (await app.nextRequest('/api/auth/logout')).flush(null);
    await app.settle();
  });
});
