import { Validators } from '@angular/forms';

import { FormConfig } from '../../shared/organisms/dynamic-form/form-config';

const INVALID_EMAIL = 'Ingrese un correo válido.';

export const LOGIN_TEXTS = {
  submit: 'Ingresar',
  badCredentials: 'Correo o contraseña incorrectos.',
} as const;

/** The maximum lengths are those of CONTRATOS.yaml. */
export const LOGIN_FORM: FormConfig = {
  fields: [
    {
      key: 'correo',
      label: 'Correo',
      type: 'email',
      required: true,
      maxLength: 254,
      autocomplete: 'username',
      validators: [Validators.email],
      messages: { required: INVALID_EMAIL, email: INVALID_EMAIL },
    },
    {
      key: 'contrasena',
      label: 'Contraseña',
      type: 'password',
      required: true,
      maxLength: 64,
      autocomplete: 'current-password',
      messages: { required: 'Ingrese su contraseña.' },
    },
  ],
};
