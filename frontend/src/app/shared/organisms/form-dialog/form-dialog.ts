import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  output,
} from '@angular/core';
import { Button } from 'primeng/button';
import { Dialog } from 'primeng/dialog';

import { TEXTS } from '../../../core/constants/texts';
import { ConfirmService } from '../../../core/dialogs/confirm.service';
import { LoadingButton } from '../../atoms/loading-button/loading-button';
import { FIRST_FIELD } from '../dynamic-form/first-field';
import { FormContext } from '../dynamic-form/form-context';

/** A modal around a form. It only closes when its parent sets `visible` to false. */
@Component({
  selector: 'app-form-dialog',
  imports: [Button, Dialog, LoadingButton],
  templateUrl: './form-dialog.html',
  styleUrl: './form-dialog.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // On the document: Escape has to work even after a click on empty space takes the focus out.
  host: { '(document:keydown.escape)': 'onEscape($event)' },
  providers: [{ provide: FormContext, useExisting: FormDialog }],
})
export class FormDialog implements FormContext {
  readonly title = input.required<string>();
  readonly visible = input.required<boolean>();
  readonly saving = input(false);
  readonly dirty = input(false);
  /** Off when the content brings its own buttons, as the step wizard does. */
  readonly showFooter = input(true);
  readonly confirm = output<void>();
  readonly cancel = output<void>();

  protected readonly texts = TEXTS;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly confirmation = inject(ConfirmService);
  private origin: HTMLElement | null = null;
  private fromClosedList = false;

  constructor() {
    // PrimeNG marks Escape as handled even with its list closed. Whether there was a list to close
    // has to be read before the control gets the key, hence the capture phase.
    const readList = ({ key, target }: KeyboardEvent) => {
      if (key !== 'Escape') return;
      this.fromClosedList =
        target instanceof Element && target.matches('[role="combobox"][aria-expanded="false"]');
    };
    document.addEventListener('keydown', readList, true);
    inject(DestroyRef).onDestroy(() => document.removeEventListener('keydown', readList, true));

    effect(() => {
      if (this.visible()) {
        this.origin = document.activeElement as HTMLElement | null;
      } else {
        this.origin?.focus();
        this.origin = null;
      }
    });
  }

  requestClose(): void {
    if (!this.visible() || this.saving()) return;

    if (this.dirty()) {
      this.confirmation.discard(() => this.cancel.emit());
    } else {
      this.cancel.emit();
    }
  }

  protected onEscape(event: Event): void {
    // Whatever is on top of the form, such as a confirmation or a dropdown, takes the key first.
    const taken = event.defaultPrevented && !this.fromClosedList;
    if (!this.visible() || taken || this.confirmation.pending) return;
    event.preventDefault();
    this.requestClose();
  }

  protected focusFirstField(): void {
    this.host.nativeElement.querySelector<HTMLElement>(`.form-dialog :is(${FIRST_FIELD})`)?.focus();
  }
}
