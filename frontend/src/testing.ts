import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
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
export function startApp(): AppHarness {
  TestBed.configureTestingModule({
    providers: [...appConfig.providers, provideHttpClientTesting()],
  });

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
