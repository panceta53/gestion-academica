import { Role } from '../auth/session.models';

export interface MenuItem {
  label: string;
  path: string;
  icon: string;
  /** Roles that may see and open the option; every role when omitted. */
  roles?: readonly Role[];
}

/** The menu and the route guards read the same list, so a permission is declared once. */
export const PAGES = {
  dashboard: { label: 'Panel', path: 'panel', icon: 'pi pi-home' },
  students: { label: 'Estudiantes', path: 'estudiantes', icon: 'pi pi-users' },
  teachers: { label: 'Profesores', path: 'profesores', icon: 'pi pi-briefcase' },
  grades: { label: 'Notas', path: 'notas', icon: 'pi pi-book' },
  users: { label: 'Usuarios', path: 'usuarios', icon: 'pi pi-key', roles: ['Administrador'] },
} satisfies Record<string, MenuItem>;

export function isAllowed(roles: readonly Role[] | undefined, role: Role): boolean {
  return !roles || roles.includes(role);
}

export function menuFor(role: Role): MenuItem[] {
  return Object.values<MenuItem>(PAGES).filter((item) => isAllowed(item.roles, role));
}
