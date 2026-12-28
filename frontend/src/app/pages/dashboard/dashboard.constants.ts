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

export const STAT_CARDS = [
  { page: PAGES.students, total: 'totalEstudiantes' },
  { page: PAGES.teachers, total: 'totalProfesores' },
  { page: PAGES.grades, total: 'totalNotas' },
] as const;
