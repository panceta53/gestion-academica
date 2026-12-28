import { Role } from '../../core/auth/session.models';
import { PAGES } from '../../core/constants/navigation';

/** `PromedioEstudiante` in CONTRATOS.yaml. */
export interface StudentAverage {
  idEstudiante: number;
  nombre: string;
  promedio: number;
}

/** `Panel` in CONTRATOS.yaml. */
export interface DashboardSummary {
  totalEstudiantes: number;
  totalProfesores: number;
  totalNotas: number;
  promedioGeneral: number | null;
  mejores: StudentAverage[];
  masBajos: StudentAverage[];
}

export const DASHBOARD_URL = '/api/panel';

export const DASHBOARD_TEXTS = {
  heading: PAGES.dashboard.label,
  view: 'Ver',
  overallAverage: 'Promedio general:',
  best: 'Mejores promedios',
  lowest: 'Promedios más bajos',
  student: 'Estudiante',
  average: 'Promedio',
  noGrades: 'Aún no hay notas registradas.',
} as const;

export interface StatCardConfig {
  page: (typeof PAGES)['students' | 'teachers' | 'grades'];
  total: 'totalEstudiantes' | 'totalProfesores' | 'totalNotas';
  /** Roles that see the card; every role when omitted. */
  roles?: readonly Role[];
}

export const STAT_CARDS: readonly StatCardConfig[] = [
  { page: PAGES.students, total: 'totalEstudiantes' },
  { page: PAGES.teachers, total: 'totalProfesores', roles: ['Administrador'] },
  { page: PAGES.grades, total: 'totalNotas' },
];
