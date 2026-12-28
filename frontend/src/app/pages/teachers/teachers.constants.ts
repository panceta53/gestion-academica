import { PAGES } from '../../core/constants/navigation';
import { PeopleScreen, personTable } from '../people/people.constants';

export const TEACHERS: PeopleScreen = {
  url: '/api/profesores',
  heading: PAGES.teachers.label,
  table: personTable('No hay profesores registrados.'),
  texts: {
    create: 'Nuevo profesor',
    edit: 'Editar profesor',
    created: 'Profesor creado correctamente.',
    updated: 'Profesor actualizado correctamente.',
    deleted: 'Profesor eliminado correctamente.',
  },
};
