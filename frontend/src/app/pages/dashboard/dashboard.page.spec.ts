import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { ADMIN, AppHarness, buttonNamed, preloadLazyPages, TEACHER } from '../../../testing';
import { SessionUser } from '../../core/auth/session.models';
import { answer, answerList, pageOf, text, visit } from '../people/people.testing';

const URL = '/api/panel';

const SUMMARY = {
  totalEstudiantes: 128,
  totalProfesores: 12,
  totalNotas: 640,
  promedioGeneral: 3.74,
  mejores: [
    { idEstudiante: 1, nombre: 'Carlos Ruiz', promedio: 4.85 },
    { idEstudiante: 2, nombre: 'María Peña', promedio: 4 },
  ],
  masBajos: [{ idEstudiante: 3, nombre: 'Pedro Díaz', promedio: 2.1 }],
};

const nextSummary = (app: AppHarness) =>
  vi.waitFor(
    () => {
      app.fixture.detectChanges();
      return app.http.expectOne(URL);
    },
    { timeout: 1000 },
  );

async function openDashboard(summary: object = SUMMARY, user: SessionUser = ADMIN) {
  const app = await visit('/panel', user);
  answer(app, await nextSummary(app), summary);
  await app.settle();
  return app;
}

const cards = (app: AppHarness) =>
  Array.from(app.page.querySelectorAll('app-stat-card'), (card) => ({
    label: card.querySelector('h2')!.textContent!.trim(),
    value: card.querySelector('.value')!.textContent!.trim(),
    link: card.querySelector('a')!.getAttribute('href'),
  }));

/** The rows of the table under a heading, as name, average and colour of the tag. */
const ranking = (app: AppHarness, heading: string) => {
  const section = Array.from(app.page.querySelectorAll('section')).find(
    (element) => element.querySelector('h2')!.textContent!.trim() === heading,
  )!;
  return Array.from(section.querySelectorAll('tbody tr'), (row) => [
    row.querySelectorAll('td')[0].textContent!.trim(),
    row.querySelectorAll('td')[1].textContent!.trim(),
    row.querySelector('.p-tag-danger') ? 'red' : 'green',
  ]);
};

describe('HU-PAN-01 · dashboard', () => {
  beforeAll(preloadLazyPages, 30_000);
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('HU-PAN-01 · E1 shows the three totals and the overall average', async () => {
    const app = await openDashboard();

    expect(app.page.querySelector('h1')!.textContent).toBe('Panel');
    expect(cards(app)).toEqual([
      { label: 'Estudiantes', value: '128', link: '/estudiantes' },
      { label: 'Profesores', value: '12', link: '/profesores' },
      { label: 'Notas', value: '640', link: '/notas' },
    ]);
    expect(text(app)).toContain('Promedio general: 3.74');
  });

  it('lists the best and the lowest averages with two decimals and their colour', async () => {
    const app = await openDashboard();

    expect(ranking(app, 'Mejores promedios')).toEqual([
      ['Carlos Ruiz', '4.85', 'green'],
      ['María Peña', '4.00', 'green'],
    ]);
    expect(ranking(app, 'Promedios más bajos')).toEqual([['Pedro Díaz', '2.10', 'red']]);
  });

  it('HU-PAN-01 · E2 shows a teacher the average the server calculated', async () => {
    const app = await openDashboard({ ...SUMMARY, totalNotas: 2, promedioGeneral: 3.5 }, TEACHER);

    expect(text(app)).toContain('Promedio general: 3.50');
  });

  it('HU-PAN-01 · E2 does not show a teacher the total of teachers', async () => {
    const app = await openDashboard(SUMMARY, TEACHER);

    expect(cards(app).map((card) => card.label)).toEqual(['Estudiantes', 'Notas']);
  });

  it('HU-PAN-01 · E3 says that there are no grades yet', async () => {
    const app = await openDashboard({
      ...SUMMARY,
      totalNotas: 0,
      promedioGeneral: null,
      mejores: [],
      masBajos: [],
    });

    expect(text(app)).toContain('Aún no hay notas registradas.');
    expect(text(app)).not.toContain('Promedio general');
    expect(app.page.querySelector('table')).toBeNull();
    expect(cards(app)[2].value).toBe('0');
  });

  it.each([
    { user: ADMIN, skeletons: 3 },
    { user: TEACHER, skeletons: 2 },
  ])(
    'shows $skeletons skeletons to the $user.rol while the summary loads',
    async ({ user, skeletons }) => {
      const app = await visit('/panel', user);
      const request = await nextSummary(app);
      app.fixture.detectChanges();

      expect(app.page.querySelectorAll('app-stat-card p-skeleton')).toHaveLength(skeletons);
      expect(text(app)).not.toContain('Aún no hay notas registradas.');

      answer(app, request, SUMMARY);
      await app.settle();
      expect(app.page.querySelector('p-skeleton')).toBeNull();
    },
  );

  it('offers a retry after a failure and keeps the menu', async () => {
    const app = await visit('/panel');
    answer(app, await nextSummary(app), null, 500);
    await app.settle();

    expect(app.page.querySelector('[role="alert"]')!.textContent).toContain(
      'No fue posible completar la operación. Intente de nuevo.',
    );
    expect(app.page.querySelector('app-stat-card')).toBeNull();
    expect(app.page.querySelector('nav a[href="/notas"]')).not.toBeNull();

    buttonNamed(app.page, 'Reintentar').click();
    answer(app, await nextSummary(app), SUMMARY);
    await app.settle();
    expect(text(app)).toContain('Promedio general: 3.74');
  });

  it('opens a list from its card', async () => {
    const app = await openDashboard();

    app.page.querySelector<HTMLAnchorElement>('a[aria-label="Ver estudiantes"]')!.click();
    await answerList(app, '/api/estudiantes', pageOf([]));

    expect(app.router.url).toContain('/estudiantes');
  });
});
