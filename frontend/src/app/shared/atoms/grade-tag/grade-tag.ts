import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Tag } from 'primeng/tag';

const PASSING_VALUE = 3;

/** The value of a grade: green from 3.00, red below. */
@Component({
  selector: 'app-grade-tag',
  imports: [Tag],
  template: `<p-tag [severity]="severity()" [value]="text()" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GradeTag {
  readonly value = input.required<number>();

  protected readonly text = computed(() => this.value().toFixed(2));
  protected readonly severity = computed(() =>
    this.value() >= PASSING_VALUE ? 'success' : 'danger',
  );
}
