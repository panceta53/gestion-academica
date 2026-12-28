import { HttpClient } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';
import { Location } from '@angular/common';
import { TestBed } from '@angular/core/testing';

import { ADMIN, AppHarness, preloadLazyPages, startApp, TEACHER } from '../testing';
import { SessionService } from './core/auth/session.service';
import { answerList, pageOf } from './pages/people/people.testing';

const EXPIRED_MESSAGE = 'Su sesión expiró. Ingrese nuevamente.';

const UNEXPECTED_MESSAGE = 'No fue posible completar la operación. Intente de nuevo.';

/** The users screen asks for its list as soon as it opens. */
const answerUsers = (app: AppHarness) => answerList(app, '/api/usuarios', pageOf([]));

async function failSessionQuery(app: AppHarness, url: string, status: number) {
  const navigation = app.router.navigateByUrl(url);
  const request = await app.nextRequest('/api/auth/me');
  if (status === 0) {
    request.error(new ProgressEvent('error'));
  } else {
    request.flush(null, { status, statusText: 'Error' });
  }
  await navigation;
  await app.settle();
}

const retryButton = (page: HTMLElement) =>
  Array.from(page.querySelectorAll('button')).find(
    (button) => button.textContent!.trim() === 'Reintentar',
  )!;

const pressEscape = (target: HTMLElement) =>
  target.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));

const menuLabels = (page: HTMLElement) =>
  Array.from(page.querySelectorAll('nav a'), (link) => link.textContent!.trim());

describe('HU-BASE-01 · navigation and session', () => {
  beforeAll(preloadLazyPages, 30_000);
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('HU-BASE-01 · E1 shows the sign-in screen when there is no session', async () => {
    const app = await startApp();

    await app.open('/notas', null);

    expect(app.router.url).toBe('/iniciar-sesion');
    expect(app.page.querySelector('h1')?.textContent).toContain('Gestión académica');
    expect(app.page.querySelector('nav')).toBeNull();
    expect(app.page.textContent).not.toContain(EXPIRED_MESSAGE);
  });

  it('HU-BASE-01 · E2 sends a teacher from /usuarios to /panel without the Usuarios option', async () => {
    const app = await startApp();

    await app.open('/usuarios', TEACHER);

    expect(app.router.url).toBe('/panel');
    expect(menuLabels(app.page)).toEqual(['Panel', 'Estudiantes', 'Profesores', 'Notas']);
  });

  it('lets an administrator open /usuarios and lists it in the menu', async () => {
    const app = await startApp();

    const navigation = app.router.navigateByUrl('/usuarios');
    (await app.nextRequest('/api/auth/me')).flush(ADMIN);
    await navigation;
    await answerUsers(app);

    expect(app.router.url).toBe('/usuarios');
    expect(menuLabels(app.page)).toContain('Usuarios');
    expect(app.page.textContent).toContain('admin@colegio.edu.co (Administrador)');
  });

  it('HU-BASE-01 · E3 reports the expired session on the sign-in screen', async () => {
    const app = await startApp();
    await app.open('/panel', TEACHER);

    TestBed.inject(HttpClient)
      .get('/api/notas')
      .subscribe({ error: () => undefined });
    (await app.nextRequest('/api/notas')).flush(null, { status: 401, statusText: 'Unauthorized' });
    await app.settle();

    expect(app.router.url).toBe('/iniciar-sesion');
    expect(app.page.textContent).toContain(EXPIRED_MESSAGE);
    expect(app.page.querySelector('nav')).toBeNull();
  });

  it('shows a single notice and redirects once when several requests get 401', async () => {
    const app = await startApp();
    await app.open('/panel', TEACHER);
    const redirect = vi.spyOn(app.router, 'navigateByUrl');

    const client = TestBed.inject(HttpClient);
    for (const url of ['/api/notas', '/api/estudiantes', '/api/profesores']) {
      client.get(url).subscribe({ error: () => undefined });
    }
    for (const url of ['/api/notas', '/api/estudiantes', '/api/profesores']) {
      (await app.nextRequest(url)).flush(null, { status: 401, statusText: 'Unauthorized' });
    }
    await app.settle();

    expect(redirect).toHaveBeenCalledTimes(1);
    expect(app.page.textContent!.split(EXPIRED_MESSAGE)).toHaveLength(2);
  });

  it('sends a cleared session to the sign-in screen while the shell is still mounted', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);

    TestBed.inject(SessionService).clear();
    await app.open('/notas');

    expect(app.router.url).toBe('/iniciar-sesion');
  });

  it('asks the server for the session only once while it is in memory', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);

    await app.router.navigateByUrl('/usuarios');
    await answerUsers(app);

    expect(app.router.url).toBe('/usuarios');
    app.http.expectNone('/api/auth/me');
  });

  it('never writes to browser storage', async () => {
    const write = vi.spyOn(Storage.prototype, 'setItem');
    const app = await startApp();

    await app.open('/panel', ADMIN);

    expect(app.router.url).toBe('/panel');
    expect(write).not.toHaveBeenCalled();
  });

  it.each(['/', '/no-existe'])('takes %s to /panel', async (url) => {
    const app = await startApp();

    await app.open(url, ADMIN);

    expect(app.router.url).toBe('/panel');
  });

  it.each([
    ['a server error', 500],
    ['a network failure', 0],
  ])('offers a retry instead of the sign-in screen after %s', async (_, status) => {
    const app = await startApp();

    await failSessionQuery(app, '/usuarios', status);

    expect(app.router.url).not.toContain('/iniciar-sesion');
    expect(app.page.textContent).toContain('No fue posible verificar su sesión.');
    expect(app.page.textContent).toContain(UNEXPECTED_MESSAGE);
    expect(app.page.querySelector('nav')).toBeNull();

    retryButton(app.page).click();
    (await app.nextRequest('/api/auth/me')).flush(ADMIN);
    await answerUsers(app);
    expect(app.router.url).toBe('/usuarios');
  });

  it('keeps the retry screen when the retry fails too', async () => {
    const app = await startApp();
    await failSessionQuery(app, '/usuarios', 500);

    retryButton(app.page).click();
    (await app.nextRequest('/api/auth/me')).flush(null, { status: 500, statusText: 'Error' });
    await app.settle();
    retryButton(app.page).click();
    (await app.nextRequest('/api/auth/me')).flush(ADMIN);
    await answerUsers(app);

    expect(app.router.url).toBe('/usuarios');
  });

  it('keeps the requested URL in the address bar when the first load fails', async () => {
    const app = await startApp();
    const location = TestBed.inject(Location);
    location.go('/usuarios');

    app.router.initialNavigation();
    (await app.nextRequest('/api/auth/me')).flush(null, { status: 500, statusText: 'Error' });
    await app.settle();

    expect(location.path()).toBe('/usuarios');
    expect(retryButton(app.page)).toBeDefined();
  });

  it('gives the session query 10 seconds before reporting a network failure', async () => {
    const app = await startApp();

    const navigation = app.router.navigateByUrl('/panel');
    const request = await app.nextRequest('/api/auth/me');
    // XHR reports an expired timeout as status 0, like any network failure.
    expect(request.request.timeout).toBe(10_000);
    request.error(new ProgressEvent('timeout'));
    await navigation;
    await app.settle();

    expect(app.page.textContent).toContain(UNEXPECTED_MESSAGE);
  });

  it('toggles the menu from the button and closes it after choosing an option', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);
    const toggle = app.page.querySelector<HTMLButtonElement>('button[aria-controls="app-menu"]')!;
    expect(toggle.getAttribute('aria-expanded')).toBe('false');

    toggle.click();
    await app.settle();
    expect(toggle.getAttribute('aria-expanded')).toBe('true');

    app.page.querySelector<HTMLAnchorElement>('nav a[href="/usuarios"]')!.click();
    await answerUsers(app);
    expect(app.router.url).toBe('/usuarios');
    expect(toggle.getAttribute('aria-expanded')).toBe('false');
  });

  it('moves focus to the content after choosing a menu option', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);
    app.page.querySelector<HTMLButtonElement>('button[aria-controls="app-menu"]')!.click();
    await app.settle();
    const link = app.page.querySelector<HTMLAnchorElement>('nav a[href="/usuarios"]')!;
    link.focus();

    link.click();
    await answerUsers(app);

    expect(document.activeElement).toBe(app.page.querySelector('#content'));
  });

  it('returns focus to the menu button when Escape closes the menu', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);
    const toggle = app.page.querySelector<HTMLButtonElement>('button[aria-controls="app-menu"]')!;
    toggle.click();
    await app.settle();
    const link = app.page.querySelector<HTMLAnchorElement>('nav a[href="/usuarios"]')!;
    link.focus();

    pressEscape(link);
    await app.settle();

    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    expect(document.activeElement).toBe(toggle);
  });

  it('leaves focus alone on Escape while the menu is closed', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);
    const link = app.page.querySelector<HTMLAnchorElement>('nav a[href="/usuarios"]')!;
    link.focus();

    pressEscape(link);
    await app.settle();

    expect(document.activeElement).toBe(link);
  });
});
