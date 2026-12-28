import { Validators } from '@angular/forms';

import { TEXTS } from '../../core/constants/texts';
import { TableAction, TableConfig } from '../../core/table/table.models';
import { FormConfig } from '../../shared/organisms/dynamic-form/form-config';

/** A student or a teacher. */
export interface Person {
  id: number;
  nombre: string;
}

/** What a screen of people has of its own. */
export interface PeopleScreen {
  url: string;
  heading: string;
  table: TableConfig<Person>;
  texts: {
    create: string;
    edit: string;
    created: string;
    updated: string;
    deleted: string;
  };
}

export const personTable = (emptyMessage: string): TableConfig<Person> => ({
  columns: [
    { key: 'id', header: 'ID', sortable: true },
    { key: 'nombre', header: 'Nombre', sortable: true },
  ],
  titleKey: 'nombre',
  searchLabel: 'Buscar por nombre',
  emptyMessage,
});

/** Only for those who may change the list (RN-08). */
export const PERSON_ACTIONS: readonly TableAction[] = [
  { id: 'edit', label: 'Editar', icon: 'pi pi-pencil' },
  { id: 'delete', label: TEXTS.confirm.delete, icon: 'pi pi-trash' },
];

const NAME_MESSAGE = 'El nombre debe tener entre 3 y 100 caracteres.';

export const PERSON_FORM: FormConfig = {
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
