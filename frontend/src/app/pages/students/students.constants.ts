import { PAGES } from '../../core/constants/navigation';
import { PeopleScreen, personTable } from '../people/people.constants';

export const STUDENTS: PeopleScreen = {
  url: '/api/estudiantes',
  heading: PAGES.students.label,
  table: personTable('No hay estudiantes registrados.'),
  texts: {
    create: 'Nuevo estudiante',
    edit: 'Editar estudiante',
    created: 'Estudiante creado correctamente.',
    updated: 'Estudiante actualizado correctamente.',
    deleted: 'Estudiante eliminado correctamente.',
  },
};
