import { Route, Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';
import { guestGuard } from './core/auth/guest.guard';
import { roleGuard } from './core/auth/role.guard';
import { MenuItem, PAGES } from './core/constants/navigation';
import { PATHS } from './core/constants/paths';
import { TEXTS } from './core/constants/texts';
import { SessionErrorPage } from './pages/session-error/session-error.page';

const placeholderPage = () =>
  import('./pages/placeholder/placeholder.page').then((module) => module.PlaceholderPage);

/** Screens already built; the rest still show the placeholder. */
const builtPages: Partial<Record<string, Route['loadComponent']>> = {
  [PAGES.grades.path]: () =>
    import('./pages/grades/grades.page').then((module) => module.GradesPage),
  [PAGES.students.path]: () =>
    import('./pages/students/students.page').then((module) => module.StudentsPage),
  [PAGES.teachers.path]: () =>
    import('./pages/teachers/teachers.page').then((module) => module.TeachersPage),
  [PAGES.users.path]: () => import('./pages/users/users.page').then((module) => module.UsersPage),
};

const page = ({ path, label, roles }: MenuItem): Route => ({
  path,
  loadComponent: builtPages[path] ?? placeholderPage,
  title: `${label} · ${TEXTS.appName}`,
  canActivate: [roleGuard],
  data: { heading: label, roles },
});

export const routes: Routes = [
  {
    path: PATHS.signIn.slice(1),
    loadComponent: () => import('./pages/login/login.page').then((module) => module.LoginPage),
    title: `${TEXTS.signIn} · ${TEXTS.appName}`,
    canActivate: [guestGuard],
  },
  {
    path: PATHS.sessionError.slice(1),
    component: SessionErrorPage,
    title: TEXTS.appName,
  },
  {
    path: '',
    loadComponent: () => import('./layout/shell-layout').then((module) => module.ShellLayout),
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: PATHS.dashboard },
      ...Object.values<MenuItem>(PAGES).map(page),
    ],
  },
  { path: '**', redirectTo: PATHS.dashboard },
];
