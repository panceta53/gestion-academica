import { ChangeDetectionStrategy, Component } from '@angular/core';

import { PeoplePage, PEOPLE_PAGE_IMPORTS } from '../people/people.page';
import { TEACHERS } from './teachers.constants';

@Component({
  selector: 'app-teachers-page',
  imports: PEOPLE_PAGE_IMPORTS,
  templateUrl: '../people/people.page.html',
  styleUrl: '../people/people.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TeachersPage extends PeoplePage {
  constructor() {
    super(TEACHERS);
  }
}
