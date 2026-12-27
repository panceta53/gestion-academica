import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';

import { SessionService } from '../../core/auth/session.service';
import { PAGES } from '../../core/constants/navigation';
import { TEXTS } from '../../core/constants/texts';
import { ConfirmService } from '../../core/dialogs/confirm.service';
import { ApiError } from '../../core/http/api-error';
import { injectPagedList } from '../../core/table/paged-list';
import { TableActionEvent, TableConfig } from '../../core/table/table.models';
import { DataTable } from '../../shared/organisms/data-table/data-table';
import { DynamicForm } from '../../shared/organisms/dynamic-form/dynamic-form';
import { FormValue } from '../../shared/organisms/dynamic-form/form-config';
import { FormDialog } from '../../shared/organisms/form-dialog/form-dialog';
import {
  Student,
  STUDENT_ACTIONS,
  STUDENT_FORM,
  STUDENT_TEXTS,
  STUDENTS_TABLE,
  STUDENTS_URL,
} from './students.constants';

@Component({
  selector: 'app-students-page',
  imports: [Button, DataTable, DynamicForm, FormDialog],
  templateUrl: './students.page.html',
  styleUrl: './students.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentsPage {
  private readonly http = inject(HttpClient);
  private readonly messages = inject(MessageService);
  private readonly confirmation = inject(ConfirmService);
  private readonly session = inject(SessionService);

  protected readonly heading = PAGES.students.label;
  protected readonly texts = STUDENT_TEXTS;
  protected readonly formConfig = STUDENT_FORM;

  protected readonly canEdit = computed(() => this.session.user()?.rol === 'Administrador');
  protected readonly tableConfig = computed<TableConfig<Student>>(() =>
    this.canEdit() ? { ...STUDENTS_TABLE, actions: STUDENT_ACTIONS } : STUDENTS_TABLE,
  );
  protected readonly list = injectPagedList<Student>(STUDENTS_URL, STUDENTS_TABLE);

  protected readonly formOpen = signal(false);
  /** The student being edited; `undefined` while a new one is written. */
  protected readonly edited = signal<Student | undefined>(undefined);
  protected readonly formValue = computed<FormValue | undefined>(() => {
    const student = this.edited();
    return student && { nombre: student.nombre };
  });
  protected readonly saving = signal(false);
  protected readonly serverErrors = signal<Record<string, string[]>>({});

  protected openForm(student?: Student): void {
    this.edited.set(student);
    this.serverErrors.set({});
    this.formOpen.set(true);
  }

  protected closeForm(): void {
    this.formOpen.set(false);
    this.saving.set(false);
  }

  protected rowAction({ id, row }: TableActionEvent<Student>): void {
    if (id === 'edit') {
      this.openForm(row);
    } else {
      this.confirmation.delete(row.nombre, () => this.deleteStudent(row));
    }
  }

  protected saveStudent(value: FormValue): void {
    const student = this.edited();
    const request = student
      ? this.http.put<Student>(`${STUDENTS_URL}/${student.id}`, value)
      : this.http.post<Student>(STUDENTS_URL, value);
    this.saving.set(true);
    this.serverErrors.set({});

    request.subscribe({
      next: (saved) => {
        this.closeForm();
        if (student) {
          this.succeeded(STUDENT_TEXTS.updated);
          this.list.reload();
        } else {
          this.succeeded(STUDENT_TEXTS.created);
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

  private deleteStudent({ id }: Student): void {
    this.http.delete(`${STUDENTS_URL}/${id}`).subscribe({
      next: () => {
        this.succeeded(STUDENT_TEXTS.deleted);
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
