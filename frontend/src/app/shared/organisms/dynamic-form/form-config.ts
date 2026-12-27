import { ValidatorFn } from '@angular/forms';

export type FieldValue = string | number | null;

export type FormValue = Record<string, FieldValue>;

export interface FieldOption {
  label: string;
  value: string | number;
}

export interface FieldConfig {
  key: string;
  label: string;
  type: 'text' | 'email' | 'password' | 'number' | 'select';
  required?: boolean;
  maxLength?: number;
  autocomplete?: string;
  hint?: string;
  /** Choices of a `select` field. */
  options?: readonly FieldOption[];
  /** Applied to the value without surrounding spaces, except on passwords. */
  validators?: ValidatorFn[];
  /** Text shown for each validation error, keyed as Angular reports it. */
  messages?: Record<string, string>;
}

export interface FormConfig {
  fields: readonly FieldConfig[];
}
