import { HttpClient } from '@angular/common/http';
import { computed, Directive, inject, signal } from '@angular/core';
import { MessageService } from 'primeng/api';

import { SessionService } from '../../core/auth/session.service';
import { TEXTS } from '../../core/constants/texts';
import { ConfirmService } from '../../core/dialogs/confirm.service';
import { ApiError } from '../../core/http/api-error';
import { injectPagedList } from '../../core/table/paged-list';
import { TableActionEvent, TableRow } from '../../core/table/table.models';
import { FormValue } from '../../shared/organisms/dynamic-form/form-config';

export interface RecordTexts {
  create: string;
  edit: string;
  created: string;
  updated: string;
  /** Only of the lists whose records can be deleted. */
  deleted?: string;
}

/** A list whose records are written in a dialog and, where allowed, deleted after a confirmation. */
@Directive()
export abstract class RecordPage<T extends TableRow> {
  private readonly http = inject(HttpClient);
  private readonly messages = inject(MessageService);
  protected readonly confirmation = inject(ConfirmService);
  protected readonly session = inject(SessionService);

  protected abstract readonly list: ReturnType<typeof injectPagedList<T>>;

  protected readonly formOpen = signal(false);
  /** The record being edited; `undefined` while a new one is written. */
  protected readonly edited = signal<T | undefined>(undefined);
  protected readonly formValue = computed<FormValue | undefined>(() => {
    const record = this.edited();
    return record && this.toFormValue(record);
  });
  protected readonly saving = signal(false);
  protected readonly serverErrors = signal<Record<string, string[]>>({});
  /** On when names repeat, so that only the default order of the API shows a new record. */
  protected readonly showsNewInDefaultOrder: boolean = false;

  protected constructor(
    private readonly url: string,
    readonly texts: RecordTexts,
  ) {}

  /** What the form starts with when a record is edited. */
  protected abstract toFormValue(record: T): FormValue;

  /** The text that finds a record with the search of the list. */
  protected abstract searchTextOf(record: T): string;

  protected confirmDeletion?(record: T, accept: () => void): void;

  /** Called with what the server answers to a create or an edit. */
  protected saved?(record: T): void;

  protected openForm(record?: T): void {
    this.edited.set(record);
    this.serverErrors.set({});
    this.formOpen.set(true);
  }

  protected closeForm(): void {
    this.formOpen.set(false);
    this.saving.set(false);
  }

  protected rowAction({ id, row }: TableActionEvent<T>): void {
    if (id === 'edit') {
      this.openForm(row);
    } else if (id === 'delete') {
      this.confirmDeletion?.(row, () => this.delete(row));
    }
  }

  protected save(value: FormValue): void {
    const record = this.edited();
    const request = record
      ? this.http.put<T>(`${this.url}/${record.id}`, value)
      : this.http.post<T>(this.url, value);
    this.saving.set(true);
    this.serverErrors.set({});

    request.subscribe({
      next: (saved) => {
        this.closeForm();
        this.saved?.(saved);
        if (record) {
          this.succeeded(this.texts.updated);
          this.list.reload();
        } else {
          this.succeeded(this.texts.created);
          this.list.show(this.searchTextOf(saved), {
            defaultOrder: this.showsNewInDefaultOrder,
          });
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

  private delete({ id }: T): void {
    this.http.delete(`${this.url}/${id}`).subscribe({
      next: () => {
        this.succeeded(this.texts.deleted!);
        this.list.reload();
      },
      error: ({ status }: ApiError) => {
        if (status === 404) this.list.reload();
      },
    });
  }

  protected succeeded(message: string): void {
    this.messages.add({ severity: 'success', summary: TEXTS.successTitle, detail: message });
  }
}
