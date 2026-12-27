import { HttpClient } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MessageService, ToastMessageOptions } from 'primeng/api';

import { ADMIN, startApp } from '../../../testing';
import { ApiError } from './api-error';

function collectNotices(): ToastMessageOptions[] {
  const notices: ToastMessageOptions[] = [];
  TestBed.inject(MessageService).messageObserver.subscribe((notice) =>
    notices.push(notice as ToastMessageOptions),
  );
  return notices;
}

async function fail(status: number, body: object | null) {
  const app = await startApp();
  await app.open('/panel', ADMIN);
  const notices = collectNotices();

  let error: ApiError | undefined;
  TestBed.inject(HttpClient)
    .post('/api/estudiantes', {})
    .subscribe({ error: (value: ApiError) => (error = value) });
  const request = await app.nextRequest('/api/estudiantes');
  if (status === 0) {
    request.error(new ProgressEvent('error'));
  } else {
    request.flush(body, { status, statusText: 'Error' });
  }

  return { app, error: error!, notices };
}

afterEach(() => TestBed.inject(HttpTestingController).verify());

describe('csrfInterceptor', () => {
  it('adds X-Requested-With to API requests', async () => {
    const app = await startApp();
    TestBed.inject(HttpClient).post('/api/auth/logout', null).subscribe();

    const request = await app.nextRequest('/api/auth/logout');

    expect(request.request.headers.get('X-Requested-With')).toBe('XMLHttpRequest');
  });
});

describe('errorInterceptor', () => {
  it('gives field errors to the caller without a notice on 400', async () => {
    const errors = { nombre: ['El nombre es obligatorio.'] };

    const { error, notices } = await fail(400, { title: 'Validation', errors });

    expect(error.status).toBe(400);
    expect(error.fieldErrors).toEqual(errors);
    expect(notices).toEqual([]);
  });

  it.each([
    [403, null, 'No tiene permisos para realizar esta acción.'],
    [404, null, 'El registro ya no existe.'],
    [409, { detail: 'Tiene 3 notas asociadas.' }, 'Tiene 3 notas asociadas.'],
    [
      500,
      { detail: 'Internal detail' },
      'No fue posible completar la operación. Intente de nuevo.',
    ],
    [0, null, 'No fue posible completar la operación. Intente de nuevo.'],
  ])('shows one red notice for status %i', async (status, body, message) => {
    const { app, error, notices } = await fail(status, body);

    expect(error.message).toBe(message);
    expect(notices).toEqual([expect.objectContaining({ severity: 'error', detail: message })]);
    expect(app.router.url).toBe('/panel');
  });

  it('announces a successful status whose body cannot be read', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);
    const notices = collectNotices();
    TestBed.inject(HttpClient)
      .get('/api/estudiantes')
      .subscribe({ error: () => undefined });

    // HttpClient reports unparsable JSON as an error that keeps the 2xx status.
    (await app.nextRequest('/api/estudiantes')).error(new ProgressEvent('error'), {
      status: 200,
      statusText: 'OK',
    });

    expect(notices).toEqual([
      expect.objectContaining({
        severity: 'error',
        detail: 'No fue posible completar la operación. Intente de nuevo.',
      }),
    ]);
  });

  it('keeps only the expired session notice until it is dismissed', async () => {
    const app = await startApp();
    await app.open('/panel', ADMIN);
    const notices = collectNotices();
    const client = TestBed.inject(HttpClient);

    client.get('/api/notas').subscribe({ error: () => undefined });
    (await app.nextRequest('/api/notas')).flush(null, { status: 500, statusText: 'Error' });
    client.get('/api/notas').subscribe({ error: () => undefined });
    (await app.nextRequest('/api/notas')).flush(null, { status: 401, statusText: 'Unauthorized' });
    await app.settle();

    expect(notices.map((notice) => !!notice.sticky)).toEqual([false, true]);
  });
});

describe('errorInterceptor on 429', () => {
  it('keeps its own text when the response has no detail, without a notice', async () => {
    const { error, notices } = await fail(429, null);

    expect(error.message).toBe('Demasiados intentos. Espere un minuto e intente de nuevo.');
    expect(notices).toEqual([]);
  });
});
