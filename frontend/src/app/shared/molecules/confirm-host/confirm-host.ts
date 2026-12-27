import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ConfirmDialog } from 'primeng/confirmdialog';

import { ConfirmService } from '../../../core/dialogs/confirm.service';

/** The confirm dialog of the application. */
@Component({
  selector: 'app-confirm-host',
  imports: [ConfirmDialog],
  // PrimeNG writes the message as HTML; record names have to stay text.
  template: `
    <p-confirmdialog (onHide)="confirmation.closed()">
      <ng-template #message let-confirmation>
        <p class="message">{{ confirmation.message }}</p>
      </ng-template>
    </p-confirmdialog>
  `,
  styles: `
    .message {
      margin: 0;
      white-space: pre-line;
      overflow-wrap: anywhere;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown.escape)': 'onEscape($event)' },
})
export class ConfirmHost {
  protected readonly confirmation = inject(ConfirmService);

  protected onEscape(event: Event): void {
    if (event.defaultPrevented || !this.confirmation.pending) return;
    event.preventDefault();
    this.confirmation.dismiss();
  }
}
