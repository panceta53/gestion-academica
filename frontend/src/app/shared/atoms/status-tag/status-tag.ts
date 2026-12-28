import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Tag } from 'primeng/tag';

import { TEXTS } from '../../../core/constants/texts';

/** Whether a record is in use, said with words and not only with the colour. */
@Component({
  selector: 'app-status-tag',
  imports: [Tag],
  template: `
    <p-tag
      [severity]="active() ? 'success' : 'secondary'"
      [value]="active() ? texts.status.active : texts.status.inactive"
    />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusTag {
  readonly active = input.required<boolean>();

  protected readonly texts = TEXTS;
}
