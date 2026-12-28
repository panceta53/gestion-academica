import { ChangeDetectionStrategy, Component } from '@angular/core';

import { PeoplePage, PEOPLE_PAGE_IMPORTS } from '../people/people.page';
import { STUDENTS } from './students.constants';

@Component({
  selector: 'app-students-page',
  imports: PEOPLE_PAGE_IMPORTS,
  templateUrl: '../people/people.page.html',
  styleUrl: '../people/people.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentsPage extends PeoplePage {
  constructor() {
    super(STUDENTS);
  }
}
