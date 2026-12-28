import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  signal,
  untracked,
  viewChildren,
} from '@angular/core';
import { Button } from 'primeng/button';
import { Step, StepList, Stepper } from 'primeng/stepper';

import { TEXTS } from '../../../core/constants/texts';
import { LoadingButton } from '../../atoms/loading-button/loading-button';
import { DynamicForm } from '../dynamic-form/dynamic-form';
import { FIRST_FIELD } from '../dynamic-form/first-field';
import { FieldConfig, FormConfig, FormValue } from '../dynamic-form/form-config';
import { FormContext } from '../dynamic-form/form-context';

export interface WizardStep {
  label: string;
  form: FormConfig;
}

type Labels = Record<string, string | undefined>;

function display(field: FieldConfig, values: FormValue, labels: Labels): string {
  const picked = labels[field.key];
  if (picked !== undefined) return picked;
  const value = values[field.key];
  const option = field.options?.find((candidate) => candidate.value === value);
  return String(option?.label ?? (value === null || value === '' ? TEXTS.form.emptyValue : value));
}

/** Forms in steps followed by a review. Every step stays alive, so going back loses nothing. */
@Component({
  selector: 'app-step-wizard',
  imports: [Button, DynamicForm, LoadingButton, Step, StepList, Stepper],
  templateUrl: './step-wizard.html',
  styleUrl: './step-wizard.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: FormContext, useExisting: StepWizard }],
})
export class StepWizard implements FormContext {
  readonly steps = input.required<WizardStep[]>();
  readonly saving = input(false);
  readonly serverErrors = input<Record<string, string[]>>({});
  readonly finish = output<FormValue>();
  readonly cancel = output<void>();

  protected readonly texts = TEXTS;
  protected readonly active = signal(0);
  protected readonly reviewing = computed(() => this.active() === this.steps().length);
  private readonly values = signal<FormValue>({});
  private readonly labels = signal<Labels>({});
  private readonly forms = viewChildren(DynamicForm);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  private readonly container = inject(FormContext, { optional: true, skipSelf: true });

  readonly visible = computed(() => this.container?.visible() ?? true);

  readonly dirty = computed(() => this.forms().some((form) => form.dirty()));

  protected readonly summary = computed(() =>
    this.steps()
      .flatMap((step) => step.form.fields)
      .filter((field) => field.type !== 'password' && (field.visibleWhen?.(this.values()) ?? true))
      .map((field) => ({
        label: field.label,
        value: display(field, this.values(), this.labels()),
      })),
  );

  constructor() {
    effect(() => {
      const keys = Object.keys(this.serverErrors());
      const step = untracked(this.steps).findIndex((candidate) =>
        candidate.form.fields.some((field) => keys.includes(field.key)),
      );
      if (step >= 0) untracked(() => this.moveTo(step));
    });
    effect(() => {
      if (!this.visible()) return;
      this.active.set(0);
      this.values.set({});
      this.labels.set({});
    });
  }

  protected next(): void {
    this.forms()[this.active()].submit();
  }

  protected completed(value: FormValue): void {
    this.values.update((values) => ({ ...values, ...value }));
    const picked = this.forms()[this.active()].labels();
    this.labels.update((labels) => ({ ...labels, ...picked }));
    this.moveTo(this.active() + 1);
  }

  protected back(): void {
    this.moveTo(this.active() - 1);
  }

  protected save(): void {
    if (!this.saving()) this.finish.emit(this.values());
  }

  /** The button that was pressed may be gone, so the focus follows to the new step. */
  private moveTo(step: number): void {
    if (step === this.active()) return;
    this.active.set(step);
    afterNextRender(() => this.focusStep(), { injector: this.injector });
  }

  private focusStep(): void {
    this.host.nativeElement
      .querySelector<HTMLElement>(`.step:not([hidden]) :is(${FIRST_FIELD}), .review`)
      ?.focus();
  }
}
