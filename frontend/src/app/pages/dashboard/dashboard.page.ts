import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Button } from 'primeng/button';
import { TableModule } from 'primeng/table';

import { SessionService } from '../../core/auth/session.service';
import { isAllowed } from '../../core/constants/navigation';
import { TEXTS } from '../../core/constants/texts';
import { GradeTag } from '../../shared/atoms/grade-tag/grade-tag';
import { StatCard } from '../../shared/molecules/stat-card/stat-card';
import {
  DASHBOARD_TEXTS,
  DASHBOARD_URL,
  DashboardSummary,
  STAT_CARDS,
} from './dashboard.constants';

/** Totals and averages as the server calculates them for the role of the session (RN-07). */
@Component({
  selector: 'app-dashboard-page',
  imports: [Button, GradeTag, StatCard, TableModule],
  templateUrl: './dashboard.page.html',
  styleUrl: './dashboard.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardPage {
  private readonly http = inject(HttpClient);

  protected readonly texts = DASHBOARD_TEXTS;
  protected readonly commonTexts = TEXTS;
  // Read once: the route is behind the session guard, so there is a user.
  private readonly role = inject(SessionService).user()!.rol;
  protected readonly cards = STAT_CARDS.filter((card) => isAllowed(card.roles, this.role));

  protected readonly summaryResource = rxResource({
    stream: () => this.http.get<DashboardSummary>(DASHBOARD_URL),
  });
  protected readonly summary = computed(() =>
    this.summaryResource.hasValue() ? this.summaryResource.value() : undefined,
  );
  protected readonly rankings = computed(() => {
    const summary = this.summary();
    return summary
      ? [
          { heading: this.texts.best, students: summary.mejores },
          { heading: this.texts.lowest, students: summary.masBajos },
        ]
      : [];
  });
}
