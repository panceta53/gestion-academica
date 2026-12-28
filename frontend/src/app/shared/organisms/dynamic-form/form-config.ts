import { ValidatorFn } from '@angular/forms';

import { RemoteSource, SelectOption } from '../../../core/options/remote-source';

/** A remote field holds the picked option while edited, and is sent as its value. */
export type FieldValue = string | number | SelectOption | null;

export type FormValue = Record<string, FieldValue>;

export type FieldOption = SelectOption;

export interface FieldConfig {
  key: string;
  label: string;
  type: 'text' | 'email' | 'password' | 'number' | 'decimal' | 'select' | 'remote';
  required?: boolean;
  maxLength?: number;
  autocomplete?: string;
  hint?: string;
  /** Choices of a `select` field. */
  options?: readonly FieldOption[];
  /** Choices of a `remote` field. */
  source?: RemoteSource;
  /** Said by a `remote` field when there are no choices. */
  emptyMessage?: string;
  /** Sent but cannot be changed. */
  disabled?: boolean;
  /** Asked only while it answers true; otherwise it is not shown, not checked and sent as `null`. */
  visibleWhen?(values: FormValue): boolean;
  /** Applied to the value without surrounding spaces, except on passwords. */
  validators?: ValidatorFn[];
  /** Text shown for each validation error, keyed as Angular reports it. */
  messages?: Record<string, string>;
}

export interface FormConfig {
  fields: readonly FieldConfig[];
}
