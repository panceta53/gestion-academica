import { Validators } from '@angular/forms';

import { TEXTS } from '../../core/constants/texts';
import { TableAction, TableConfig } from '../../core/table/table.models';
import { FormConfig } from '../../shared/organisms/dynamic-form/form-config';

export const STUDENTS_URL = '/api/estudiantes';

export interface Student {
  id: number;
  nombre: string;
}

export const STUDENT_TEXTS = {
  create: 'Nuevo estudiante',
  edit: 'Editar estudiante',
  created: 'Estudiante creado correctamente.',
  updated: 'Estudiante actualizado correctamente.',
  deleted: 'Estudiante eliminado correctamente.',
} as const;

export const STUDENTS_TABLE: TableConfig<Student> = {
  columns: [
    { key: 'id', header: 'ID', sortable: true },
    { key: 'nombre', header: 'Nombre', sortable: true },
  ],
  titleKey: 'nombre',
  searchLabel: 'Buscar por nombre',
  emptyMessage: 'No hay estudiantes registrados.',
};

/** Only for those who may change the students (RN-08). */
export const STUDENT_ACTIONS: readonly TableAction[] = [
  { id: 'edit', label: 'Editar', icon: 'pi pi-pencil' },
  { id: 'delete', label: TEXTS.confirm.delete, icon: 'pi pi-trash' },
];

const NAME_MESSAGE = 'El nombre debe tener entre 3 y 100 caracteres.';

export const STUDENT_FORM: FormConfig = {
  fields: [
    {
      key: 'nombre',
      label: 'Nombre',
      type: 'text',
      required: true,
      autocomplete: 'off',
      // No maxLength on the input: it would cut a pasted name without saying so.
      validators: [Validators.minLength(3), Validators.maxLength(100)],
      messages: { required: NAME_MESSAGE, minlength: NAME_MESSAGE, maxlength: NAME_MESSAGE },
    },
  ],
};
