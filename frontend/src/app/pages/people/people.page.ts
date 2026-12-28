import { computed, Directive, Signal } from '@angular/core';
import { Button } from 'primeng/button';

import { injectPagedList } from '../../core/table/paged-list';
import { TableConfig } from '../../core/table/table.models';
import { DataTable } from '../../shared/organisms/data-table/data-table';
import { DynamicForm } from '../../shared/organisms/dynamic-form/dynamic-form';
import { FormValue } from '../../shared/organisms/dynamic-form/form-config';
import { FormDialog } from '../../shared/organisms/form-dialog/form-dialog';
import { RecordPage } from '../record-page/record.page';
import { PeopleScreen, Person, PERSON_ACTIONS, PERSON_FORM } from './people.constants';

/** What the components of a screen of people import for the shared template. */
export const PEOPLE_PAGE_IMPORTS = [Button, DataTable, DynamicForm, FormDialog];

/**
 * A list of people who are kept by name, which the administrator may change.
 * Students and teachers only differ in their `PeopleScreen`.
 */
@Directive()
export abstract class PeoplePage extends RecordPage<Person> {
  protected readonly heading: string;
  protected readonly formConfig = PERSON_FORM;

  protected readonly canEdit = computed(() => this.session.user()?.rol === 'Administrador');
  protected readonly tableConfig: Signal<TableConfig<Person>>;
  protected readonly list: ReturnType<typeof injectPagedList<Person>>;

  protected constructor(screen: PeopleScreen) {
    super(screen.url, screen.texts);
    this.heading = screen.heading;
    this.tableConfig = computed(() =>
      this.canEdit() ? { ...screen.table, actions: PERSON_ACTIONS } : screen.table,
    );
    this.list = injectPagedList<Person>(screen.url, screen.table);
  }

  protected toFormValue({ nombre }: Person): FormValue {
    return { nombre };
  }

  protected searchTextOf({ nombre }: Person): string {
    return nombre;
  }

  protected override confirmDeletion({ nombre }: Person, accept: () => void): void {
    this.confirmation.delete(nombre, accept);
  }
}
