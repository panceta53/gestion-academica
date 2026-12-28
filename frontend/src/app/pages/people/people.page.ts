import { HttpClient } from '@angular/common/http';
import { computed, Directive, inject, Signal, signal } from '@angular/core';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';

import { SessionService } from '../../core/auth/session.service';
import { TEXTS } from '../../core/constants/texts';
import { ConfirmService } from '../../core/dialogs/confirm.service';
import { ApiError } from '../../core/http/api-error';
import { injectPagedList } from '../../core/table/paged-list';
import { TableActionEvent, TableConfig } from '../../core/table/table.models';
import { DataTable } from '../../shared/organisms/data-table/data-table';
import { DynamicForm } from '../../shared/organisms/dynamic-form/dynamic-form';
import { FormValue } from '../../shared/organisms/dynamic-form/form-config';
import { FormDialog } from '../../shared/organisms/form-dialog/form-dialog';
import { PeopleScreen, Person, PERSON_ACTIONS, PERSON_FORM } from './people.constants';

/** What the components of a screen of people import for the shared template. */
export const PEOPLE_PAGE_IMPORTS = [Button, DataTable, DynamicForm, FormDialog];

/**
 * A list of people who are kept by name, which the administrator may change.
 * Students and teachers only differ in their `PeopleScreen`.
 */
@Directive()
export abstract class PeoplePage {
  private readonly http = inject(HttpClient);
  private readonly messages = inject(MessageService);
  private readonly confirmation = inject(ConfirmService);
  private readonly session = inject(SessionService);
  private readonly screen: PeopleScreen;

  protected readonly heading: string;
  protected readonly texts: PeopleScreen['texts'];
  protected readonly formConfig = PERSON_FORM;

  protected readonly canEdit = computed(() => this.session.user()?.rol === 'Administrador');
  protected readonly tableConfig: Signal<TableConfig<Person>>;
  protected readonly list: ReturnType<typeof injectPagedList<Person>>;

  protected readonly formOpen = signal(false);
  /** The person being edited; `undefined` while a new one is written. */
  protected readonly edited = signal<Person | undefined>(undefined);
  protected readonly formValue = computed<FormValue | undefined>(() => {
    const person = this.edited();
    return person && { nombre: person.nombre };
  });
  protected readonly saving = signal(false);
  protected readonly serverErrors = signal<Record<string, string[]>>({});

  protected constructor(screen: PeopleScreen) {
    this.screen = screen;
    this.heading = screen.heading;
    this.texts = screen.texts;
    this.tableConfig = computed(() =>
      this.canEdit() ? { ...screen.table, actions: PERSON_ACTIONS } : screen.table,
    );
    this.list = injectPagedList<Person>(screen.url, screen.table);
  }

  protected openForm(person?: Person): void {
    this.edited.set(person);
    this.serverErrors.set({});
    this.formOpen.set(true);
  }

  protected closeForm(): void {
    this.formOpen.set(false);
    this.saving.set(false);
  }

  protected rowAction({ id, row }: TableActionEvent<Person>): void {
    if (id === 'edit') {
      this.openForm(row);
    } else {
      this.confirmation.delete(row.nombre, () => this.delete(row));
    }
  }

  protected save(value: FormValue): void {
    const person = this.edited();
    const request = person
      ? this.http.put<Person>(`${this.screen.url}/${person.id}`, value)
      : this.http.post<Person>(this.screen.url, value);
    this.saving.set(true);
    this.serverErrors.set({});

    request.subscribe({
      next: (saved) => {
        this.closeForm();
        if (person) {
          this.succeeded(this.texts.updated);
          this.list.reload();
        } else {
          this.succeeded(this.texts.created);
          this.list.show(saved.nombre);
        }
      },
      // The interceptor announces what every screen reports the same way.
      error: ({ status, fieldErrors }: ApiError) => {
        this.saving.set(false);
        this.serverErrors.set(fieldErrors);
        if (status === 404) {
          this.closeForm();
          this.list.reload();
        }
      },
    });
  }

  private delete({ id }: Person): void {
    this.http.delete(`${this.screen.url}/${id}`).subscribe({
      next: () => {
        this.succeeded(this.texts.deleted);
        this.list.reload();
      },
      error: ({ status }: ApiError) => {
        if (status === 404) this.list.reload();
      },
    });
  }

  private succeeded(message: string): void {
    this.messages.add({ severity: 'success', summary: TEXTS.successTitle, detail: message });
  }
}
