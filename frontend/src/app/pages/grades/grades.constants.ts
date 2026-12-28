import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';

import { PAGES } from '../../core/constants/navigation';
import { DECIMAL } from '../../core/format/decimal';
import { RemoteSource, SelectOption } from '../../core/options/remote-source';
import { TableAction, TableConfig, TableFilter } from '../../core/table/table.models';
import { FieldConfig, FormConfig } from '../../shared/organisms/dynamic-form/form-config';
import { PERSON_ACTIONS } from '../people/people.constants';
import { RecordTexts } from '../record-page/record.page';

/** `Nota` in CONTRATOS.yaml. */
export interface Grade {
  id: number;
  nombre: string;
  idProfesor: number;
  nombreProfesor: string;
  idEstudiante: number;
  nombreEstudiante: string;
  valor: number;
}

export const GRADES_URL = '/api/notas';
export const GRADES_HEADING = PAGES.grades.label;
export const GRADE_ACTIONS: readonly TableAction[] = PERSON_ACTIONS;

export const GRADE_TEXTS: RecordTexts = {
  create: 'Nueva nota',
  edit: 'Editar nota',
  created: 'Nota creada correctamente.',
  updated: 'Nota actualizada correctamente.',
  deleted: 'Nota eliminada correctamente.',
};

export const deleteGradeQuestion = ({ nombre, nombreEstudiante }: Grade) =>
  `¿Desea eliminar la nota "${nombre}" de ${nombreEstudiante}?\nEsta acción no se puede deshacer.`;

export const STUDENT_FILTER = { key: 'idEstudiante', label: 'Estudiante' };
export const TEACHER_FILTER = { key: 'idProfesor', label: 'Profesor' };

const HIGHEST_VALUE = 5;
const NAME_MESSAGE = 'El nombre debe tener entre 3 y 100 caracteres.';
const VALUE_MESSAGE = 'El valor debe estar entre 0.00 y 5.00.';

export const VALUE_FILTER: TableFilter = {
  key: 'valorMin',
  label: 'Valor mínimo',
  range: {
    to: { key: 'valorMax', label: 'Valor máximo' },
    highest: HIGHEST_VALUE,
    invalidMessage: VALUE_MESSAGE,
    orderMessage: 'El valor mínimo no puede ser mayor que el máximo.',
  },
};

/** A teacher only has their own grades, so there is no teacher column for them (RN-07). */
export const gradeTable = (
  withTeacher: boolean,
  filters: readonly TableFilter[],
): TableConfig<Grade> => ({
  columns: [
    { key: 'nombre', header: 'Nota', sortable: true },
    { key: 'nombreEstudiante', header: 'Estudiante', sortable: true, sortKey: 'estudiante' },
    ...(withTeacher
      ? [
          {
            key: 'nombreProfesor',
            header: 'Profesor',
            sortable: true,
            sortKey: 'profesor',
          } as const,
        ]
      : []),
    { key: 'valor', header: 'Valor', sortable: true, type: 'grade' },
  ],
  titleKey: 'nombre',
  subtitleKey: 'nombreEstudiante',
  searchLabel: 'Buscar por nombre',
  emptyMessage: 'No hay notas registradas.',
  filters,
  actions: GRADE_ACTIONS,
});

const gradeValue = ({ value }: AbstractControl<string>): ValidationErrors | null =>
  !value || (DECIMAL.test(value) && Number(value) <= HIGHEST_VALUE) ? null : { range: true };

/** Without a source of teachers the field is left out: the server takes the one of the session. */
export const gradeForm = (students: RemoteSource, teachers?: RemoteSource): FormConfig => ({
  fields: [
    {
      key: 'nombre',
      label: 'Nombre de la nota',
      type: 'text',
      required: true,
      autocomplete: 'off',
      validators: [Validators.minLength(3), Validators.maxLength(100)],
      messages: { required: NAME_MESSAGE, minlength: NAME_MESSAGE, maxlength: NAME_MESSAGE },
    },
    remoteField('idEstudiante', 'Estudiante', 'Seleccione un estudiante.', students),
    ...(teachers
      ? [remoteField('idProfesor', 'Profesor', 'Seleccione un profesor.', teachers)]
      : []),
    {
      key: 'valor',
      label: 'Valor (0.00 a 5.00)',
      type: 'decimal',
      required: true,
      validators: [gradeValue],
      messages: { required: VALUE_MESSAGE, range: VALUE_MESSAGE },
    },
  ],
});

function remoteField(
  key: string,
  label: string,
  message: string,
  source: RemoteSource,
): FieldConfig {
  return { key, label, type: 'remote', required: true, source, messages: { required: message } };
}

export const option = (value: number, label: string): SelectOption => ({ value, label });
