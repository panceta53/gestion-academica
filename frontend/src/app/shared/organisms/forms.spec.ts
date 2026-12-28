import { HttpClient } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';
import { Component, inject, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Validators } from '@angular/forms';

import { buttonNamed, render, typeInto } from '../../../testing';
import { ConfirmService } from '../../core/dialogs/confirm.service';
import { ConfirmHost } from '../molecules/confirm-host/confirm-host';
import { DynamicForm } from './dynamic-form/dynamic-form';
import { FormConfig, FormValue } from './dynamic-form/form-config';
import { FormDialog } from './form-dialog/form-dialog';
import { StepWizard, WizardStep } from './step-wizard/step-wizard';

const NAME_MESSAGE = 'El nombre debe tener entre 3 y 100 caracteres.';

const NAME_FORM: FormConfig = {
  fields: [
    {
      key: 'nombre',
      label: 'Nombre',
      type: 'text',
      required: true,
      validators: [Validators.minLength(3)],
      messages: { required: NAME_MESSAGE, minlength: NAME_MESSAGE },
    },
  ],
};

const TWO_FIELD_FORM: FormConfig = {
  fields: [...NAME_FORM.fields, { key: 'apodo', label: 'Apodo', type: 'text' }],
};

@Component({
  imports: [ConfirmHost, DynamicForm, FormDialog],
  template: `
    <button type="button" id="origin" (click)="visible.set(true)">Nuevo</button>
    <app-form-dialog
      title="Nuevo estudiante"
      [visible]="visible()"
      [saving]="saving()"
      [dirty]="form.dirty()"
      (confirm)="form.submit()"
      (cancel)="visible.set(false)"
    >
      <app-dynamic-form
        #form
        [config]="config()"
        [value]="value()"
        [serverErrors]="serverErrors()"
        (submitted)="save($event)"
      />
    </app-form-dialog>
    <app-confirm-host />
  `,
})
class DialogHost {
  private readonly http = inject(HttpClient);
  readonly config = signal(NAME_FORM);
  readonly value = signal<FormValue | undefined>(undefined);
  readonly visible = signal(false);
  readonly saving = signal(false);
  readonly serverErrors = signal<Record<string, string[]>>({});

  save(value: FormValue): void {
    this.saving.set(true);
    this.http.post('/api/estudiantes', value).subscribe({
      next: () => this.visible.set(false),
      error: (error) => {
        this.saving.set(false);
        this.serverErrors.set(error.fieldErrors);
      },
    });
  }
}

@Component({
  imports: [ConfirmHost],
  template: `
    <button type="button" (click)="remove()">Quitar</button>
    <table>
      <tbody>
        @for (name of names(); track name) {
          <tr>
            <td>{{ name }}</td>
          </tr>
        }
      </tbody>
    </table>
    <app-confirm-host />
  `,
})
class DeleteHost {
  private readonly http = inject(HttpClient);
  private readonly confirm = inject(ConfirmService);
  readonly names = signal(['María Peña']);

  readonly name = signal('María Peña');

  remove(): void {
    this.confirm.delete(this.name(), () =>
      this.http.delete('/api/estudiantes/2').subscribe(() => this.names.set([])),
    );
  }
}

const STEPS: WizardStep[] = [
  { label: 'Datos', form: NAME_FORM },
  {
    label: 'Acceso',
    form: {
      fields: [
        { key: 'clave', label: 'Clave', type: 'password' },
        {
          key: 'rol',
          label: 'Rol',
          type: 'select',
          options: [{ label: 'Profesor', value: 'P' }],
        },
      ],
    },
  },
];

@Component({
  imports: [StepWizard],
  template: `
    <app-step-wizard
      [steps]="steps"
      [saving]="saving()"
      [serverErrors]="serverErrors()"
      (finish)="finished.push($event); saving.set(true)"
      (cancel)="cancelled = true"
    />
  `,
})
class WizardHost {
  readonly steps = STEPS;
  readonly saving = signal(false);
  readonly serverErrors = signal<Record<string, string[]>>({});
  readonly finished: FormValue[] = [];
  cancelled = false;
}

const dialog = (page: HTMLElement) => page.querySelector<HTMLElement>('.form-dialog');

/** PrimeNG appends the confirm dialog to the body. */
const confirmation = () => document.querySelector<HTMLElement>('.p-confirmdialog');

const pressEscape = (target: Element) =>
  target.dispatchEvent(
    new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }),
  );

@Component({
  imports: [ConfirmHost, FormDialog, StepWizard],
  template: `
    <button type="button" (click)="visible.set(true)">Nuevo</button>
    <app-form-dialog
      title="Nuevo profesor"
      [visible]="visible()"
      [dirty]="wizard.dirty()"
      [showFooter]="false"
      (cancel)="visible.set(false)"
    >
      <app-step-wizard #wizard [steps]="steps" (cancel)="visible.set(false)" />
    </app-form-dialog>
    <app-confirm-host />
  `,
})
class WizardDialogHost {
  readonly steps = STEPS;
  readonly visible = signal(false);
}

/**
 * jsdom has no implicit submission, so this does what a browser does with Enter in a text field:
 * unless the key is handled, a form with a submit button or a single field is submitted.
 */
function pressEnter(input: HTMLInputElement): void {
  const enter = new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true });
  if (!input.dispatchEvent(enter)) return;
  const form = input.form!;
  if (form.querySelector('[type="submit"]') || form.querySelectorAll('input').length === 1) {
    form.requestSubmit();
  }
}

/** The key goes to whatever has the focus, as in a browser. */
const pressEscapeOnFocused = () => pressEscape(document.activeElement!);

/**
 * PrimeNG focuses the reject button on its own, but not in jsdom, where it takes every element
 * for hidden. This puts the focus where a browser does.
 */
const focusConfirmation = () => buttonNamed(confirmation()!, 'Cancelar').focus();

const nameOf = (element: Element) =>
  element
    .getAttribute('aria-labelledby')!
    .split(' ')
    .map((id) => document.getElementById(id)?.textContent?.trim())
    .join(' ');

async function openDialog() {
  const view = await render(DialogHost);
  const origin = view.page.querySelector<HTMLButtonElement>('#origin')!;
  origin.focus();
  origin.click();
  await view.settle();
  const input = await vi.waitFor(() => {
    const element = view.page.querySelector<HTMLInputElement>('.form-dialog input');
    expect(element).not.toBeNull();
    return element!;
  });
  return { ...view, origin, input };
}

describe('HU-BASE-03 · dynamic form and dialog', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('HU-BASE-03 · E1 sends nothing when a deletion is cancelled', async () => {
    const { page, settle } = await render(DeleteHost);

    buttonNamed(page, 'Quitar').click();
    await settle();
    expect(confirmation()!.textContent).toContain('¿Desea eliminar a "María Peña"?');
    buttonNamed(confirmation()!, 'Cancelar').click();
    await settle();

    TestBed.inject(HttpTestingController).expectNone('/api/estudiantes/2');
    expect(page.querySelector('td')!.textContent).toContain('María Peña');
  });

  it('shows the record name as plain text', async () => {
    const { settle, fixture } = await render(DeleteHost);

    fixture.componentInstance.name.set('<b>María</b>');
    await settle();
    fixture.componentInstance.remove();
    await settle();

    expect(confirmation()!.textContent).toContain('<b>María</b>');
    expect(confirmation()!.querySelector('b')).toBeNull();
  });

  it('deletes only after the confirmation is accepted', async () => {
    const { page, settle } = await render(DeleteHost);
    buttonNamed(page, 'Quitar').click();
    await settle();

    buttonNamed(confirmation()!, 'Eliminar').click();

    TestBed.inject(HttpTestingController).expectOne('/api/estudiantes/2').flush(null);
    await settle();
    expect(page.querySelector('td')).toBeNull();
  });

  it('HU-BASE-03 · E2 sends a single request when Guardar is pressed twice', async () => {
    const { page, settle, fixture, input } = await openDialog();
    typeInto(input, '  María Peña  ');

    buttonNamed(page, 'Guardar').click();
    fixture.detectChanges();
    buttonNamed(page, 'Guardar').click();

    const request = TestBed.inject(HttpTestingController).expectOne('/api/estudiantes');
    expect(request.request.body).toEqual({ nombre: 'María Peña' });
    request.flush({});
    await settle();
  });

  it('shows a field error after leaving the field', async () => {
    const { page, settle, input } = await openDialog();
    expect(page.textContent).not.toContain(NAME_MESSAGE);

    typeInto(input, 'Ma');
    input.dispatchEvent(new Event('blur'));
    await settle();

    expect(page.textContent).toContain(NAME_MESSAGE);
    expect(input.getAttribute('aria-invalid')).toBe('true');
  });

  it('shows the errors on save and sends nothing', async () => {
    const { page, settle } = await openDialog();

    buttonNamed(page, 'Guardar').click();
    await settle();

    expect(page.textContent).toContain(NAME_MESSAGE);
    TestBed.inject(HttpTestingController).expectNone('/api/estudiantes');
  });

  it('puts a server error under its field and keeps the dialog open with the data', async () => {
    const { page, settle, input } = await openDialog();
    typeInto(input, 'María');
    buttonNamed(page, 'Guardar').click();

    TestBed.inject(HttpTestingController)
      .expectOne('/api/estudiantes')
      .flush(
        { errors: { nombre: ['Ese nombre no es válido.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle();

    expect(dialog(page)!.textContent).toContain('Ese nombre no es válido.');
    expect(input.value).toBe('María');
  });

  it('keeps the dialog open with the data after a server failure', async () => {
    const { page, settle, input } = await openDialog();
    typeInto(input, 'María');
    buttonNamed(page, 'Guardar').click();

    TestBed.inject(HttpTestingController)
      .expectOne('/api/estudiantes')
      .flush(null, { status: 500, statusText: 'Error' });
    await settle();

    expect(dialog(page)).not.toBeNull();
    expect(input.value).toBe('María');
  });

  it('moves focus to the first field and returns it to the button that opened it', async () => {
    const { page, settle, origin, input } = await openDialog();
    await vi.waitFor(() => expect(document.activeElement).toBe(input));

    buttonNamed(page, 'Cancelar').click();
    await settle();

    expect(document.activeElement).toBe(origin);
  });

  it.each([
    ['Cancelar', (page: HTMLElement) => buttonNamed(page, 'Cancelar').click()],
    ['Escape', (page: HTMLElement) => pressEscape(page.querySelector('.form-dialog input')!)],
  ])('asks before discarding changes on %s', async (_, close) => {
    const { page, settle, input, fixture } = await openDialog();
    typeInto(input, 'María');
    await settle();

    close(page);
    await settle();
    expect(confirmation()!.textContent).toContain('Hay cambios sin guardar.');
    expect(fixture.componentInstance.visible()).toBe(true);

    buttonNamed(confirmation()!, 'Descartar').click();
    await settle();
    expect(fixture.componentInstance.visible()).toBe(false);
  });

  it('closes without asking when nothing changed', async () => {
    const { page, settle, input, fixture } = await openDialog();

    pressEscape(input);
    await settle();

    expect(fixture.componentInstance.visible()).toBe(false);
    expect(confirmation()).toBeNull();
  });
});

describe('HU-BASE-03 · keyboard and focus', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('sends a single request when Enter is pressed again while saving', async () => {
    const { settle, fixture, input } = await openDialog();
    typeInto(input, 'María');

    pressEnter(input);
    fixture.detectChanges();
    pressEnter(input);

    TestBed.inject(HttpTestingController).expectOne('/api/estudiantes').flush({});
    await settle();
  });

  it('saves with Enter in a form with several fields', async () => {
    const view = await render(DialogHost);
    view.fixture.componentInstance.config.set(TWO_FIELD_FORM);
    view.fixture.componentInstance.visible.set(true);
    await view.settle();
    const input = view.page.querySelector<HTMLInputElement>('.form-dialog input')!;
    typeInto(input, 'María');

    pressEnter(input);

    TestBed.inject(HttpTestingController).expectOne('/api/estudiantes').flush({});
    await view.settle();
  });

  it.each([
    ['a new record', undefined, ''],
    ['the same record', { nombre: 'Ana Torres' }, 'Ana Torres'],
  ])('starts clean when reopened for %s', async (_, value, initial) => {
    const view = await render(DialogHost);
    const host = view.fixture.componentInstance;
    host.value.set(value);
    const open = async () => {
      host.visible.set(true);
      await view.settle();
      return view.page.querySelector<HTMLInputElement>('.form-dialog input')!;
    };
    typeInto(await open(), 'Ma');
    buttonNamed(view.page, 'Guardar').click();
    await view.settle();
    buttonNamed(view.page, 'Cancelar').click();
    await view.settle();
    buttonNamed(confirmation()!, 'Descartar').click();
    await view.settle();

    const input = await open();

    expect(input.value).toBe(initial);
    expect(view.page.textContent).not.toContain(NAME_MESSAGE);
    buttonNamed(view.page, 'Cancelar').click();
    await view.settle();
    expect(host.visible()).toBe(false);
  });

  it('starts the wizard over when the dialog is reopened', async () => {
    const view = await render(WizardDialogHost);
    const host = view.fixture.componentInstance;
    host.visible.set(true);
    await view.settle();
    typeInto(view.page.querySelector('input')!, 'María');
    buttonNamed(view.page, 'Siguiente').click();
    await view.settle();
    host.visible.set(false);
    await view.settle();

    host.visible.set(true);
    await view.settle();

    expect(view.page.querySelector('[aria-current="step"]')!.textContent).toContain('Datos');
    expect(view.page.querySelector('input')!.value).toBe('');
  });

  it('closes a confirmation with Escape without accepting it', async () => {
    const { page, settle } = await render(DeleteHost);
    buttonNamed(page, 'Quitar').click();
    await settle();
    focusConfirmation();

    pressEscapeOnFocused();
    await settle();

    await vi.waitFor(() => expect(confirmation()).toBeNull());
    TestBed.inject(HttpTestingController).expectNone('/api/estudiantes/2');
  });

  it.each(['Cancelar', 'Escape'])('returns the focus after a confirmation: %s', async (way) => {
    const { page, settle } = await render(DeleteHost);
    const origin = buttonNamed(page, 'Quitar');
    origin.focus();
    origin.click();
    await settle();
    focusConfirmation();

    if (way === 'Escape') pressEscapeOnFocused();
    else buttonNamed(confirmation()!, way).click();
    await settle();

    expect(document.activeElement).toBe(origin);
  });

  it('closes the form with Escape after the focus left it', async () => {
    const { settle, fixture } = await openDialog();
    (document.activeElement as HTMLElement).blur();

    pressEscape(document.body);
    await settle();

    expect(fixture.componentInstance.visible()).toBe(false);
  });

  it('keeps the form open when Escape dismisses the confirmation on top of it', async () => {
    const { settle, input, fixture } = await openDialog();
    typeInto(input, 'María');
    await settle();
    pressEscape(input);
    await settle();
    focusConfirmation();

    pressEscapeOnFocused();
    await settle();

    await vi.waitFor(() => expect(confirmation()).toBeNull());
    expect(fixture.componentInstance.visible()).toBe(true);
    expect(input.value).toBe('María');
  });

  it('returns the focus to the opener after the changes are discarded', async () => {
    const { page, settle, origin, input } = await openDialog();
    typeInto(input, 'María');
    await settle();
    buttonNamed(page, 'Cancelar').click();
    await settle();
    focusConfirmation();

    buttonNamed(confirmation()!, 'Descartar').click();
    await settle();

    expect(document.activeElement).toBe(origin);
  });

  it('moves the focus to each new step of the wizard', async () => {
    const { field, press, review } = await openWizard();
    typeInto(field('Nombre'), 'María');

    await press('Siguiente');
    expect(document.activeElement).toBe(field('Clave'));

    await press('Siguiente');
    expect(document.activeElement).toBe(review()!.parentElement);

    await press('Atrás');
    expect(document.activeElement).toBe(field('Clave'));
  });

  it('names the dialog after its title', async () => {
    const { page } = await openDialog();

    expect(nameOf(page.querySelector('[role="dialog"]')!)).toBe('Nuevo estudiante');
  });

  it('names a select after its label', async () => {
    const { page, field, press } = await openWizard();
    typeInto(field('Nombre'), 'María');
    await press('Siguiente');

    expect(nameOf(page.querySelector('[role="combobox"]')!)).toBe('Rol');
  });
});

async function openWizard() {
  const view = await render(WizardHost);
  const field = (label: string) => {
    const found = Array.from(view.page.querySelectorAll('label')).find((element) =>
      element.textContent!.includes(label),
    )!;
    return view.page.querySelector<HTMLInputElement>(`[id="${found.htmlFor}"]`)!;
  };
  const press = async (name: string) => {
    buttonNamed(view.page, name).click();
    await view.settle();
  };
  const review = () => view.page.querySelector('dl');
  return { ...view, field, press, review };
}

describe('HU-BASE-03 · step wizard', () => {
  it('HU-BASE-03 · E3 stays on the step and shows the message under the field', async () => {
    const { page, press } = await openWizard();

    await press('Siguiente');

    expect(page.textContent).toContain(NAME_MESSAGE);
    expect(page.querySelector('[aria-current="step"]')!.textContent).toContain('Datos');
  });

  it('keeps what was typed when going back', async () => {
    const { field, press } = await openWizard();
    typeInto(field('Nombre'), 'María');
    await press('Siguiente');
    typeInto(field('Clave'), 'abc12345');

    await press('Atrás');
    expect(field('Nombre').value).toBe('María');
    await press('Siguiente');

    expect(field('Clave').value).toBe('abc12345');
  });

  it('ends in a review without the password and finishes once', async () => {
    const { field, press, review, fixture } = await openWizard();
    typeInto(field('Nombre'), 'María');
    await press('Siguiente');
    typeInto(field('Clave'), 'abc12345');
    await press('Siguiente');

    expect(review()!.textContent).toContain('María');
    expect(review()!.textContent).not.toContain('abc12345');
    await press('Guardar');
    await press('Guardar');

    expect(fixture.componentInstance.finished).toEqual([
      { nombre: 'María', clave: 'abc12345', rol: null },
    ]);
  });

  it('returns to the step of a server error', async () => {
    const { page, field, press, settle, fixture } = await openWizard();
    typeInto(field('Nombre'), 'María');
    await press('Siguiente');
    await press('Siguiente');

    fixture.componentInstance.serverErrors.set({ nombre: ['Ese nombre ya existe.'] });
    await settle();

    expect(page.querySelector('[aria-current="step"]')!.textContent).toContain('Datos');
    expect(page.textContent).toContain('Ese nombre ya existe.');
  });

  it('reports the cancellation', async () => {
    const { press, fixture } = await openWizard();

    await press('Cancelar');

    expect(fixture.componentInstance.cancelled).toBe(true);
  });

  it('lets the password be shown with the keyboard', async () => {
    const { page, field, press, settle } = await openWizard();
    typeInto(field('Nombre'), 'María');
    await press('Siguiente');
    const toggle = page.querySelector<HTMLButtonElement>('[aria-label="Mostrar contraseña"]')!;
    expect(field('Clave').type).toBe('password');

    toggle.click();
    await settle();

    expect(field('Clave').type).toBe('text');
    expect(toggle.getAttribute('aria-pressed')).toBe('true');
  });
});
