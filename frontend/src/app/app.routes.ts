import { Route, Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';
import { roleGuard } from './core/auth/role.guard';
import { MenuItem, PAGES } from './core/constants/navigation';
import { PATHS } from './core/constants/paths';
import { TEXTS } from './core/constants/texts';
import { ShellLayout } from './layout/shell-layout';
import { PlaceholderPage } from './pages/placeholder/placeholder.page';
import { SignInPlaceholderPage } from './pages/placeholder/sign-in-placeholder.page';
import { SessionErrorPage } from './pages/session-error/session-error.page';

const page = ({ path, label, roles }: MenuItem): Route => ({
  path,
  component: PlaceholderPage,
  title: `${label} · ${TEXTS.appName}`,
  canActivate: [roleGuard],
  data: { heading: label, roles },
});

export const routes: Routes = [
  {
    path: PATHS.signIn.slice(1),
    component: SignInPlaceholderPage,
    title: `${TEXTS.signIn} · ${TEXTS.appName}`,
  },
  {
    path: PATHS.sessionError.slice(1),
    component: SessionErrorPage,
    title: TEXTS.appName,
  },
  {
    path: '',
    component: ShellLayout,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: PATHS.dashboard },
      ...Object.values<MenuItem>(PAGES).map(page),
    ],
  },
  { path: '**', redirectTo: PATHS.dashboard },
];
