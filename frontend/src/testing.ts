import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';

import { App } from './app/app';
import { appConfig } from './app/app.config';
import { SessionUser } from './app/core/auth/session.models';

export const ADMIN: SessionUser = {
  id: 1,
  correo: 'admin@colegio.edu.co',
  rol: 'Administrador',
  idProfesor: null,
  nombreProfesor: null,
};

export const TEACHER: SessionUser = {
  id: 2,
  correo: 'ana@colegio.edu.co',
  rol: 'Profesor',
  idProfesor: 1,
  nombreProfesor: 'Ana Torres',
};

const EMPTY_SUMMARY = {
  totalEstudiantes: 0,
  totalProfesores: 0,
  totalNotas: 0,
  promedioGeneral: null,
  mejores: [],
  masBajos: [],
};

export interface AppHarness {
  fixture: ComponentFixture<App>;
  http: HttpTestingController;
  router: Router;
  page: HTMLElement;
  /** Navigates and answers the session query: a user means 200, `null` means 401. */
  open(url: string, sessionUser?: SessionUser | null): Promise<void>;
  nextRequest(url: string): Promise<TestRequest>;
  settle(): Promise<void>;
}

/** Boots the real application (routes, guards, interceptors) with a fake HTTP backend. */
export async function startApp(): Promise<AppHarness> {
  TestBed.configureTestingModule({
    imports: [App],
    providers: [...appConfig.providers, provideHttpClientTesting()],
  });

  // The deferred toast makes the metadata of the application asynchronous.
  await TestBed.compileComponents();
  const fixture = TestBed.createComponent(App);
  const http = TestBed.inject(HttpTestingController);
  const router = TestBed.inject(Router);

  // Most specs only pass through the dashboard, the landing screen, so its summary is answered
  // here; a pending request would keep the application from becoming stable. The specs of the
  // dashboard answer it themselves before settling.
  const settle = async () => {
    const stable = fixture.whenStable().then(() => true);
    const tick = () => new Promise<false>((resolve) => setTimeout(resolve, 5, false));
    // The request can be sent while waiting: after signing in, the screen loads lazily.
    do {
      fixture.detectChanges();
      for (const request of http.match('/api/panel')) {
        if (!request.cancelled) request.flush(EMPTY_SUMMARY);
      }
    } while (!(await Promise.race([stable, tick()])));
    fixture.detectChanges();
  };

  const nextRequest = (url: string) => vi.waitFor(() => http.expectOne(url), { timeout: 500 });

  return {
    fixture,
    http,
    router,
    page: fixture.nativeElement as HTMLElement,
    settle,
    nextRequest,
    async open(url, sessionUser) {
      const navigation = router.navigateByUrl(url);
      if (sessionUser !== undefined) {
        const me = await nextRequest('/api/auth/me');
        if (sessionUser) {
          me.flush(sessionUser);
        } else {
          me.flush(null, { status: 401, statusText: 'Unauthorized' });
        }
      }
      await navigation;
      await settle();
    },
  };
}

/** Renders a host component with the providers of the application and a fake HTTP backend. */
export async function render<T>(host: Type<T>) {
  TestBed.configureTestingModule({
    providers: [...appConfig.providers, provideHttpClientTesting()],
  });
  const fixture = TestBed.createComponent(host);
  const settle = async () => {
    await fixture.whenStable();
    fixture.detectChanges();
  };
  await settle();
  return { fixture, settle, page: fixture.nativeElement as HTMLElement };
}

export function buttonNamed(root: HTMLElement, name: string): HTMLButtonElement {
  const button = Array.from(root.querySelectorAll('button')).find(
    (element) => element.textContent!.trim() === name,
  );
  if (!button) throw new Error(`There is no button named "${name}"`);
  return button;
}

export function typeInto(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

/**
 * Call from `beforeAll`. Importing a lazy page for the first time takes seconds on a cold worker,
 * which would otherwise count against the timeout of whichever test navigates there first.
 */
export const preloadLazyPages = () =>
  Promise.all([
    import('./app/pages/login/login.page'),
    import('./app/pages/dashboard/dashboard.page'),
    import('./app/pages/students/students.page'),
    import('./app/pages/teachers/teachers.page'),
    import('./app/pages/grades/grades.page'),
    import('./app/pages/users/users.page'),
    import('./app/layout/shell-layout'),
  ]);

const realComputedStyle = window.getComputedStyle.bind(window);
const LIST_SIZES = ['offsetHeight', 'offsetWidth', 'offsetParent'];

/**
 * jsdom has no layout and the virtual scroller of the selectors renders nothing without one, so
 * every element gets the size of a list. Undone with `restoreListLayout` and `unstubAllGlobals`.
 */
export function fakeListLayout(): void {
  const size = { configurable: true, get: () => 200 };
  Object.defineProperty(HTMLElement.prototype, 'offsetHeight', size);
  Object.defineProperty(HTMLElement.prototype, 'offsetWidth', size);
  Object.defineProperty(HTMLElement.prototype, 'offsetParent', {
    configurable: true,
    get(this: HTMLElement) {
      return this.parentElement;
    },
  });
  // The scroller also measures the paddings of its list, which jsdom leaves empty.
  const padding = {
    paddingTop: '0px',
    paddingRight: '0px',
    paddingBottom: '0px',
    paddingLeft: '0px',
  };
  vi.stubGlobal('getComputedStyle', (element: Element) =>
    element.matches('.p-virtualscroller-content') ? padding : realComputedStyle(element),
  );
  // Not implemented by jsdom; PrimeNG scrolls its lists.
  Element.prototype.scrollTo = () => undefined;
  Element.prototype.scrollIntoView = () => undefined;
}

export function restoreListLayout(): void {
  const prototype = HTMLElement.prototype as unknown as Record<string, unknown>;
  LIST_SIZES.forEach((name) => delete prototype[name]);
}
