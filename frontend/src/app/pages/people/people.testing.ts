import { TestRequest } from '@angular/common/http/testing';

import { ADMIN, AppHarness, buttonNamed, startApp, typeInto } from '../../../testing';
import { SessionUser } from '../../core/auth/session.models';

// What the screens of students and teachers are driven with.

type Row = { id: number; nombre: string };

export function pageOf<T extends Row>(items: T[], total = items.length) {
  return {
    items,
    paginaActual: 1,
    tamanioPagina: 10,
    totalRegistros: total,
    totalPaginas: Math.ceil(total / 10),
  };
}

export const nextList = (app: AppHarness, url: string) =>
  vi.waitFor(
    () => {
      app.fixture.detectChanges();
      return app.http.expectOne((request) => request.url === url && request.method === 'GET');
    },
    { timeout: 1000 },
  );

export const write = (app: AppHarness, method: string, url: string) =>
  vi.waitFor(() => app.http.expectOne({ method, url }), { timeout: 500 });

export const noWrites = (app: AppHarness) =>
  app.http.expectNone((request) => request.method !== 'GET');

// `settle` waits for the pending requests, so it is only used once every one is answered.
export function answer(app: AppHarness, request: TestRequest, body: unknown, status = 200) {
  request.flush(body as object, { status, statusText: String(status) });
  app.fixture.detectChanges();
}

/** Like `app.open`, without waiting for the list the page asks for. */
export async function visit(url: string, user: SessionUser = ADMIN) {
  const app = await startApp();
  const navigation = app.router.navigateByUrl(url);
  (await app.nextRequest('/api/auth/me')).flush(user);
  await navigation;
  return app;
}

export async function answerList(app: AppHarness, url: string, body: unknown, status = 200) {
  answer(app, await nextList(app, url), body, status);
  await app.settle();
}

export const text = (app: AppHarness) => app.page.textContent!.replace(/\s+/g, ' ');
export const rows = (app: AppHarness) =>
  Array.from(app.page.querySelectorAll('tbody tr'), (row) =>
    row.querySelectorAll('td')[0].textContent!.trim(),
  );
export const dialog = (app: AppHarness) => app.page.querySelector<HTMLElement>('.form-dialog');
export const dialogTitle = (app: AppHarness) =>
  dialog(app)!.querySelector('h2')!.textContent!.trim();
export const rowButton = (app: AppHarness, label: string) =>
  app.page.querySelector<HTMLButtonElement>(`[aria-label="${label}"]`)!;
/** PrimeNG appends the confirm dialog to the body. */
export const confirmation = () => document.querySelector<HTMLElement>('.p-confirmdialog')!;
/** The toast is appended inside the application. */
export const alerts = (app: AppHarness, severity: 'success' | 'error') =>
  Array.from(app.page.querySelectorAll(`.p-toast-message-${severity} .p-toast-detail`), (alert) =>
    alert.textContent!.trim(),
  );

export const searchBox = (app: AppHarness) =>
  app.page.querySelector<HTMLInputElement>('input[type="search"]')!;

export async function nameField(app: AppHarness) {
  await app.settle();
  return vi.waitFor(() => {
    app.fixture.detectChanges();
    const input = app.page.querySelector<HTMLInputElement>('.form-dialog input');
    expect(input).not.toBeNull();
    return input!;
  });
}

export async function openEdit(app: AppHarness, name: string) {
  rowButton(app, `Editar ${name}`).click();
  return nameField(app);
}

export async function save(app: AppHarness, input: HTMLInputElement, name: string) {
  typeInto(input, name);
  buttonNamed(dialog(app)!, 'Guardar').click();
  app.fixture.detectChanges();
}

export async function confirmDeletion(app: AppHarness, name: string) {
  rowButton(app, `Eliminar ${name}`).click();
  await app.settle();
  buttonNamed(confirmation(), 'Eliminar').click();
  app.fixture.detectChanges();
}
