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

  const settle = async () => {
    await fixture.whenStable();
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
    import('./app/pages/students/students.page'),
    import('./app/pages/teachers/teachers.page'),
    import('./app/layout/shell-layout'),
  ]);
