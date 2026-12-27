import { Signal } from '@angular/core';

/** What a form needs to know about the container it lives in, such as a dialog. */
export abstract class FormContext {
  /** While true the form does not submit. */
  abstract readonly saving: Signal<boolean>;
  /** The form starts over each time this turns true. */
  abstract readonly visible: Signal<boolean>;
}
