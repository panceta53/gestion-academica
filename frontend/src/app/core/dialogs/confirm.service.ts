import { inject, Injectable } from '@angular/core';
import { ConfirmationService } from 'primeng/api';

import { TEXTS } from '../constants/texts';

/** The single way to ask for confirmation; the shell renders the only `p-confirmdialog`. */
@Injectable({ providedIn: 'root' })
export class ConfirmService {
  private readonly confirmation = inject(ConfirmationService);
  private origin: HTMLElement | null = null;
  private open = false;

  /** True while a confirmation is waiting for an answer. */
  get pending(): boolean {
    return this.open;
  }

  delete(
    name: string,
    accept: () => void,
    question: string = TEXTS.confirm.deleteQuestion(name),
  ): void {
    this.ask(TEXTS.confirm.deleteTitle, question, TEXTS.confirm.delete, accept);
  }

  /** Any other action that is worth asking about. */
  confirm(title: string, question: string, acceptLabel: string, accept: () => void): void {
    this.ask(title, question, acceptLabel, accept);
  }

  discard(accept: () => void): void {
    this.ask(
      TEXTS.confirm.discardTitle,
      TEXTS.confirm.discardQuestion,
      TEXTS.confirm.discard,
      accept,
    );
  }

  /** Closes the confirmation without accepting it. */
  dismiss(): void {
    this.confirmation.close();
  }

  /** The confirm dialog reports here that it closed, however it did. */
  closed(): void {
    this.open = false;
    this.origin?.focus();
    this.origin = null;
  }

  private ask(header: string, message: string, acceptLabel: string, accept: () => void): void {
    if (!this.open) this.origin = document.activeElement as HTMLElement | null;
    this.open = true;
    this.confirmation.confirm({
      header,
      message,
      accept,
      acceptButtonProps: { label: acceptLabel, severity: 'danger' },
      rejectButtonProps: { label: TEXTS.form.cancel, severity: 'secondary', outlined: true },
      // Pressing Enter right away must not destroy anything.
      defaultFocus: 'reject',
      // Also turns off the Escape key of PrimeNG: the confirm host handles it.
      closable: false,
    });
  }
}
