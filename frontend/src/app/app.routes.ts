import { Route, Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';
import { guestGuard } from './core/auth/guest.guard';
import { roleGuard } from './core/auth/role.guard';
import { MenuItem, PAGES } from './core/constants/navigation';
import { PATHS } from './core/constants/paths';
import { TEXTS } from './core/constants/texts';
import { SessionErrorPage } from './pages/session-error/session-error.page';

/** The screen behind each option of the menu. */
const screens: Record<keyof typeof PAGES, Route['loadComponent']> = {
  dashboard: () =>
    import('./pages/dashboard/dashboard.page').then((module) => module.DashboardPage),
  grades: () => import('./pages/grades/grades.page').then((module) => module.GradesPage),
  students: () => import('./pages/students/students.page').then((module) => module.StudentsPage),
  teachers: () => import('./pages/teachers/teachers.page').then((module) => module.TeachersPage),
  users: () => import('./pages/users/users.page').then((module) => module.UsersPage),
};

const page = ([key, { path, label, roles }]: [string, MenuItem]): Route => ({
  path,
  loadComponent: screens[key as keyof typeof PAGES],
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
      ...Object.entries<MenuItem>(PAGES).map(page),
    ],
  },
  { path: '**', redirectTo: PATHS.dashboard },
];
