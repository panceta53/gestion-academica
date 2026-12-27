import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { SessionService } from '../core/auth/session.service';
import { menuFor } from '../core/constants/navigation';
import { AppShell } from '../shared/templates/app-shell/app-shell';

/** Connects the presentational shell to the session. Signing out arrives with HU-AUT-01. */
@Component({
  selector: 'app-shell-layout',
  imports: [AppShell, RouterOutlet],
  template: `
    <app-shell [user]="user()" [menuItems]="menuItems()">
      <router-outlet />
    </app-shell>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellLayout {
  protected readonly user = inject(SessionService).user;
  protected readonly menuItems = computed(() => {
    const user = this.user();
    return user ? menuFor(user.rol) : [];
  });
}
