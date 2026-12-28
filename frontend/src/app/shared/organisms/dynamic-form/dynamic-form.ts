import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { InputNumber } from 'primeng/inputnumber';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';

import { TEXTS } from '../../../core/constants/texts';
import { withPoint } from '../../../core/format/decimal';
import { FormField } from '../../molecules/form-field/form-field';
import { RemoteSelect } from '../../molecules/remote-select/remote-select';
import { FieldConfig, FieldValue, FormConfig, FormValue } from './form-config';
import { FormContext } from './form-context';

let instances = 0;

const emptyValue = (field: FieldConfig): FieldValue =>
  field.type === 'select' || field.type === 'remote' ? null : '';

function normalize(field: FieldConfig, value: FieldValue): FieldValue {
  if (value && typeof value === 'object') return value.value;
  if (typeof value !== 'string' || field.type === 'password') return value;
  return field.type === 'decimal' ? withPoint(value.trim()) : value.trim();
}

/** The value as the server reads it. */
function outgoing(field: FieldConfig, value: FieldValue): FieldValue {
  const sent = normalize(field, value);
  return field.type === 'decimal' && sent !== '' ? Number(sent) : sent;
}

/** Validators see the value as it will be sent. */
function validatorFor(field: FieldConfig): ValidatorFn {
  const rules = Validators.compose([
    ...(field.required ? [Validators.required] : []),
    ...(field.validators ?? []),
  ]);
  return (control: AbstractControl<FieldValue>) =>
    rules?.(new FormControl(normalize(field, control.value))) ?? null;
}

@Component({
  selector: 'app-dynamic-form',
  imports: [ReactiveFormsModule, FormField, InputNumber, InputText, RemoteSelect, Select],
  templateUrl: './dynamic-form.html',
  styleUrl: './dynamic-form.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DynamicForm {
  readonly config = input.required<FormConfig>();
  readonly value = input<FormValue>();
  /** `errors` of a 400 response, by field. */
  readonly serverErrors = input<Record<string, string[]>>({});
  readonly submitted = output<FormValue>();

  protected readonly texts = TEXTS;
  protected readonly idPrefix = `form-${++instances}`;
  protected readonly revealed = signal<Record<string, boolean>>({});

  protected readonly form = computed(
    () =>
      new FormGroup<Record<string, FormControl<FieldValue>>>(
        Object.fromEntries(
          this.config().fields.map((field) => [
            field.key,
            new FormControl<FieldValue>(emptyValue(field), validatorFor(field)),
          ]),
        ),
      ),
  );

  private readonly context = inject(FormContext, { optional: true });

  /** Bumped on every form event, which is what makes the control state reactive. */
  private readonly revision = signal(0);

  /** A plain signal: the parent may read it before the inputs of this form are set. */
  private readonly changed = signal(false);
  readonly dirty = this.changed.asReadonly();

  constructor() {
    effect((onCleanup) => {
      const form = this.form();
      untracked(() => this.applyConditions(form));
      const subscription = form.events.subscribe(() => {
        this.applyConditions(form);
        this.revision.update((revision) => revision + 1);
        this.changed.set(form.dirty);
      });
      onCleanup(() => subscription.unsubscribe());
    });
    // Also runs when the container is shown again, so that nothing is left from the last time.
    effect(() => {
      const form = this.form();
      const value = this.value();
      if (this.context?.visible() === false) return;

      untracked(() => {
        const empty = this.config().fields.map((field) => [field.key, emptyValue(field)]);
        form.reset({ ...Object.fromEntries(empty), ...value });
        this.revealed.set({});
      });
    });
    effect(() => {
      const form = this.form();
      const errors = Object.entries(this.serverErrors());
      untracked(() => {
        for (const [key, [message]] of errors) {
          const control = form.controls[key];
          control?.setErrors({ server: message });
          control?.markAsTouched();
        }
      });
    });
  }

  /** Emits the values when they are valid; otherwise shows every error. */
  submit(): void {
    if (this.context?.saving()) return;

    const form = this.form();
    // A server error is cleared by sending again, not only by editing the field.
    Object.values(form.controls).forEach((control) => control.updateValueAndValidity());
    if (form.invalid) {
      form.markAllAsTouched();
      return;
    }
    const values = form.getRawValue();
    this.submitted.emit(
      Object.fromEntries(
        this.config().fields.map((field) => [
          field.key,
          field.visibleWhen?.(values) === false ? null : outgoing(field, values[field.key]),
        ]),
      ),
    );
  }

  /** The names picked in the fields whose value is only an id, for whoever shows what was chosen. */
  labels(): Record<string, string | undefined> {
    return Object.fromEntries(
      Object.entries(this.form().getRawValue()).map(([key, value]) => [
        key,
        value && typeof value === 'object' ? value.label : undefined,
      ]),
    );
  }

  protected shown(field: FieldConfig): boolean {
    this.revision();
    return field.visibleWhen?.(this.form().getRawValue()) ?? true;
  }

  /** A disabled control takes no input and is left out of the validity of the form. */
  private applyConditions(form: FormGroup<Record<string, FormControl<FieldValue>>>): void {
    const values = form.getRawValue();
    for (const field of this.config().fields) {
      const control = form.controls[field.key];
      const off = !!field.disabled || field.visibleWhen?.(values) === false;
      if (off === control.disabled) continue;
      // Silently, since this runs while the form reports an event.
      if (off) control.disable({ emitEvent: false });
      else control.enable({ emitEvent: false });
    }
  }

  /**
   * Browsers only submit on Enter when there is a submit button or a single field, and they do it
   * even while saving. Handling the key makes every form behave the same.
   */
  protected submitOnEnter(event: Event): void {
    // A handled key already did something else, such as picking an option of an open list.
    if (event.defaultPrevented || !(event.target instanceof HTMLInputElement)) return;
    event.preventDefault();
    this.submit();
  }

  protected errorFor(field: FieldConfig): string | null {
    this.revision();
    const control = this.form().controls[field.key];
    if (!control?.touched || !control.errors) return null;

    const [key, detail] = Object.entries(control.errors)[0];
    if (key === 'server') return detail as string;
    return field.messages?.[key] ?? TEXTS.form.invalidValue;
  }

  /** Shows a point as soon as a comma is typed, keeping the cursor where it was. */
  protected showPoint(key: string, input: HTMLInputElement): void {
    if (!input.value.includes(',')) return;
    const { selectionStart, selectionEnd } = input;
    input.value = withPoint(input.value);
    input.setSelectionRange(selectionStart, selectionEnd);
    this.form().controls[key].setValue(input.value, { emitModelToViewChange: false });
  }

  protected toggle(key: string): void {
    this.revealed.update((revealed) => ({ ...revealed, [key]: !revealed[key] }));
  }
}
