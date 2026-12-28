import { ChangeDetectionStrategy, Component, computed } from '@angular/core';
import { Button } from 'primeng/button';

import {
  injectRemoteSource,
  injectSelectedOption,
  RemoteSource,
} from '../../core/options/remote-source';
import { injectPagedList } from '../../core/table/paged-list';
import { TableConfig, TableFilter } from '../../core/table/table.models';
import { DataTable } from '../../shared/organisms/data-table/data-table';
import { DynamicForm } from '../../shared/organisms/dynamic-form/dynamic-form';
import { FormValue } from '../../shared/organisms/dynamic-form/form-config';
import { FormDialog } from '../../shared/organisms/form-dialog/form-dialog';
import { RecordPage } from '../record-page/record.page';
import {
  deleteGradeQuestion,
  Grade,
  GRADE_TEXTS,
  gradeForm,
  GRADES_HEADING,
  GRADES_URL,
  gradeTable,
  option,
  STUDENT_FILTER,
  TEACHER_FILTER,
  VALUE_FILTER,
} from './grades.constants';

const STUDENTS_URL = '/api/estudiantes';
const TEACHERS_URL = '/api/profesores';

@Component({
  selector: 'app-grades-page',
  imports: [Button, DataTable, DynamicForm, FormDialog],
  templateUrl: './grades.page.html',
  styleUrl: '../people/people.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GradesPage extends RecordPage<Grade> {
  protected readonly heading = GRADES_HEADING;
  // Every student has a "Parcial 1"; the API lists the newest first.
  protected override readonly showsNewInDefaultOrder = true;

  // What a teacher may touch is enforced by the server; this only decides what is shown.
  private readonly isAdmin = this.session.user()?.rol === 'Administrador';
  private readonly students = injectRemoteSource(STUDENTS_URL);
  private readonly teachers = injectRemoteSource(TEACHERS_URL);

  protected readonly formConfig = gradeForm(
    this.students,
    this.isAdmin ? this.teachers : undefined,
  );
  protected readonly tableConfig: TableConfig<Grade> = gradeTable(this.isAdmin, [
    this.remoteFilter(STUDENT_FILTER, STUDENTS_URL, this.students),
    // Still sent for a teacher who writes it in the URL, so that the server answers that it may not.
    this.isAdmin
      ? this.remoteFilter(TEACHER_FILTER, TEACHERS_URL, this.teachers)
      : { ...TEACHER_FILTER, hidden: true },
    VALUE_FILTER,
  ]);
  protected readonly list = injectPagedList<Grade>(GRADES_URL, this.tableConfig);

  constructor() {
    super(GRADES_URL, GRADE_TEXTS);
  }

  protected toFormValue(grade: Grade): FormValue {
    return {
      nombre: grade.nombre,
      idEstudiante: option(grade.idEstudiante, grade.nombreEstudiante),
      idProfesor: option(grade.idProfesor, grade.nombreProfesor),
      valor: grade.valor.toFixed(2),
    };
  }

  protected searchTextOf({ nombre }: Grade): string {
    return nombre;
  }

  protected override confirmDeletion(grade: Grade, accept: () => void): void {
    this.confirmation.delete(grade.nombre, accept, deleteGradeQuestion(grade));
  }

  private remoteFilter(
    filter: { key: string; label: string },
    url: string,
    source: RemoteSource,
  ): TableFilter {
    const id = computed(() => this.list.query().filtros[filter.key]);
    return { ...filter, remote: { source, selected: injectSelectedOption(url, id) } };
  }
}
