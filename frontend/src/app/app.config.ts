import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideBrowserGlobalErrorListeners,
  provideEnvironmentInitializer,
} from '@angular/core';
import {
  NavigationEnd,
  NavigationSkipped,
  provideRouter,
  Router,
  TitleStrategy,
  withComponentInputBinding,
  withViewTransitions,
} from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';

import { routes } from './app.routes';
import { TEXTS } from './core/constants/texts';
import { csrfInterceptor } from './core/http/csrf.interceptor';
import { errorInterceptor } from './core/http/error.interceptor';
import { AcademicPreset } from './core/theme/theme';

// Going Back restores the title stored in the history entry, while the document still holds the
// title of the screen being shown, so writing that same title again would be ignored.
function restoreTitleAfterNavigation(): void {
  const router = inject(Router);
  const titles = inject(TitleStrategy);
  router.events.subscribe((event) => {
    if (event instanceof NavigationEnd || event instanceof NavigationSkipped) {
      // Cleared first so that the write is a real change.
      document.title = '';
      titles.updateTitle(router.routerState.snapshot);
    }
  });
}

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(
      routes,
      withComponentInputBinding(),
      withViewTransitions({ skipInitialTransition: true }),
    ),
    provideEnvironmentInitializer(restoreTitleAfterNavigation),
    provideHttpClient(withInterceptors([csrfInterceptor, errorInterceptor])),
    providePrimeNG({
      theme: { preset: AcademicPreset, options: { darkModeSelector: false } },
      translation: TEXTS.primeng,
    }),
    MessageService,
    ConfirmationService,
  ],
};
