import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Button } from 'primeng/button';

import { injectRemoteSource } from '../../core/options/remote-source';
import { injectPagedList } from '../../core/table/paged-list';
import { TableActionEvent } from '../../core/table/table.models';
import { DataTable } from '../../shared/organisms/data-table/data-table';
import { DynamicForm } from '../../shared/organisms/dynamic-form/dynamic-form';
import { FormValue } from '../../shared/organisms/dynamic-form/form-config';
import { FormDialog } from '../../shared/organisms/form-dialog/form-dialog';
import { StepWizard } from '../../shared/organisms/step-wizard/step-wizard';
import { RecordPage } from '../record-page/record.page';
import {
  STATUS_CHANGES,
  User,
  USER_TEXTS,
  userEditForm,
  USERS_HEADING,
  USERS_URL,
  userSteps,
  userTable,
} from './users.constants';

/** Only for administrators: the route guard hides it and the API enforces it. */
@Component({
  selector: 'app-users-page',
  imports: [Button, DataTable, DynamicForm, FormDialog, StepWizard],
  templateUrl: './users.page.html',
  styleUrl: '../people/people.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPage extends RecordPage<User> {
  protected readonly heading = USERS_HEADING;

  private readonly api = inject(HttpClient);
  private readonly ownId = this.session.user()?.id;
  // An account can only be linked to a teacher that has none.
  private readonly teachers = injectRemoteSource('/api/profesores', { sinUsuario: true });

  protected readonly tableConfig = userTable(this.ownId);
  protected readonly list = injectPagedList<User>(USERS_URL, this.tableConfig);
  protected readonly steps = userSteps(this.teachers);
  private readonly ownForm = userEditForm(this.teachers, true);
  private readonly otherForm = userEditForm(this.teachers, false);
  protected readonly editForm = computed(() =>
    this.edited()?.id === this.ownId ? this.ownForm : this.otherForm,
  );

  constructor() {
    super(USERS_URL, USER_TEXTS);
  }

  protected override rowAction(event: TableActionEvent<User>): void {
    if (event.id === 'deactivate' || event.id === 'activate') {
      this.confirmStatus(event.row, STATUS_CHANGES[event.id]);
    } else {
      super.rowAction(event);
    }
  }

  protected toFormValue({ correo, rol, idProfesor, nombreProfesor }: User): FormValue {
    return {
      correo,
      contrasena: '',
      rol,
      idProfesor: idProfesor ? { value: idProfesor, label: nombreProfesor ?? '' } : null,
    };
  }

  protected searchTextOf({ correo }: User): string {
    return correo;
  }

  // The header shows the email of the session, which may be the one just edited.
  protected override saved({ id, correo }: User): void {
    const user = this.session.user();
    if (user && user.id === id) this.session.start({ ...user, correo });
  }

  private confirmStatus(
    user: User,
    change: (typeof STATUS_CHANGES)[keyof typeof STATUS_CHANGES],
  ): void {
    this.confirmation.confirm(change.title, change.question(user), change.accept, () =>
      this.api.patch(`${USERS_URL}/${user.id}/estado`, { activo: change.active }).subscribe({
        next: () => {
          this.succeeded(change.done);
          this.list.reload();
        },
        // Already announced; the account may not be as the table shows it.
        error: () => this.list.reload(),
      }),
    );
  }
}
