import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';

import { Role } from '../../core/auth/session.models';
import { PAGES } from '../../core/constants/navigation';
import { RemoteSource } from '../../core/options/remote-source';
import { TableConfig } from '../../core/table/table.models';
import { FieldConfig, FormConfig } from '../../shared/organisms/dynamic-form/form-config';
import { WizardStep } from '../../shared/organisms/step-wizard/step-wizard';
import { RecordTexts } from '../record-page/record.page';

/** `Usuario` in CONTRATOS.yaml. */
export interface User {
  id: number;
  correo: string;
  rol: Role;
  idProfesor: number | null;
  nombreProfesor: string | null;
  activo: boolean;
}

export const USERS_URL = '/api/usuarios';
export const USERS_HEADING = PAGES.users.label;

export const USER_TEXTS: RecordTexts = {
  create: 'Nuevo usuario',
  edit: 'Editar usuario',
  created: 'Usuario creado correctamente.',
  updated: 'Usuario actualizado correctamente.',
};

/** What is asked and said when an account is switched, by the action of the row. */
export const STATUS_CHANGES = {
  deactivate: {
    active: false,
    title: 'Desactivar usuario',
    question: ({ correo }: User) => `¿Desea desactivar a "${correo}"? No podrá ingresar.`,
    accept: 'Desactivar',
    done: 'Usuario desactivado correctamente.',
  },
  activate: {
    active: true,
    title: 'Activar usuario',
    question: ({ correo }: User) => `¿Desea activar a "${correo}"?`,
    accept: 'Activar',
    done: 'Usuario activado correctamente.',
  },
} as const;

/** Nobody may deactivate their own account (RN-17). */
export const userTable = (ownId: number | undefined): TableConfig<User> => ({
  columns: [
    { key: 'correo', header: 'Correo', sortable: true },
    { key: 'rol', header: 'Rol', sortable: true },
    { key: 'nombreProfesor', header: 'Profesor' },
    { key: 'activo', header: 'Estado', type: 'status' },
  ],
  titleKey: 'correo',
  searchLabel: 'Buscar por correo',
  emptyMessage: 'No hay usuarios registrados.',
  actions: [
    { id: 'edit', label: 'Editar', icon: 'pi pi-pencil' },
    {
      id: 'deactivate',
      label: STATUS_CHANGES.deactivate.accept,
      icon: 'pi pi-power-off',
      shownFor: ({ id, activo }) => activo && id !== ownId,
    },
    {
      id: 'activate',
      label: STATUS_CHANGES.activate.accept,
      icon: 'pi pi-check-circle',
      shownFor: ({ activo }) => !activo,
    },
  ],
});

const EMAIL_MESSAGE = 'Ingrese un correo válido.';
const PASSWORD_MESSAGE = 'La contraseña debe tener entre 8 y 64 caracteres, con letras y números.';
const TEACHER_MESSAGE = 'Seleccione el profesor vinculado.';
// RN-14: 8 to 64 printable ASCII characters, with at least one letter and one number.
const PASSWORD = /^(?=.*[A-Za-z])(?=.*[0-9])[\x20-\x7E]{8,64}$/;

const password = ({ value }: AbstractControl<string>): ValidationErrors | null =>
  !value || PASSWORD.test(value) ? null : { password: true };

const emailField: FieldConfig = {
  key: 'correo',
  label: 'Correo',
  type: 'email',
  required: true,
  autocomplete: 'off',
  validators: [Validators.email],
  messages: { required: EMAIL_MESSAGE, email: EMAIL_MESSAGE },
};

const passwordField = (required: boolean): FieldConfig => ({
  key: 'contrasena',
  label: 'Contraseña',
  type: 'password',
  required,
  // Keeps the browser from filling in the password of whoever is signed in.
  autocomplete: 'new-password',
  hint: required
    ? 'Mínimo 8 caracteres, con letras y números.'
    : 'Déjela vacía para conservar la actual.',
  validators: [password],
  messages: { required: PASSWORD_MESSAGE, password: PASSWORD_MESSAGE },
});

const roleField = (locked: boolean): FieldConfig => ({
  key: 'rol',
  label: 'Rol',
  type: 'select',
  required: true,
  options: [
    { value: 'Administrador', label: 'Administrador' },
    { value: 'Profesor', label: 'Profesor' },
  ],
  disabled: locked,
  hint: locked ? 'No puede modificar su propio rol.' : undefined,
  messages: { required: 'Seleccione un rol.' },
});

/** Only a teacher account is linked to a teacher (RN-15). */
const teacherField = (teachers: RemoteSource): FieldConfig => ({
  key: 'idProfesor',
  label: 'Profesor vinculado',
  type: 'remote',
  required: true,
  source: teachers,
  emptyMessage: 'No hay profesores disponibles.',
  visibleWhen: ({ rol }) => rol === 'Profesor',
  messages: { required: TEACHER_MESSAGE },
});

export const userSteps = (teachers: RemoteSource): WizardStep[] => [
  { label: 'Cuenta', form: { fields: [emailField, passwordField(true)] } },
  { label: 'Rol', form: { fields: [roleField(false), teacherField(teachers)] } },
];

export const userEditForm = (teachers: RemoteSource, ownAccount: boolean): FormConfig => ({
  fields: [emailField, passwordField(false), roleField(ownAccount), teacherField(teachers)],
});
