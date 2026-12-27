import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { finalize } from 'rxjs';

import { SessionService } from '../core/auth/session.service';
import { menuFor } from '../core/constants/navigation';
import { PATHS } from '../core/constants/paths';
import { ConfirmHost } from '../shared/molecules/confirm-host/confirm-host';
import { AppShell } from '../shared/templates/app-shell/app-shell';

/** Connects the presentational shell to the session. */
@Component({
  selector: 'app-shell-layout',
  imports: [AppShell, ConfirmHost, RouterOutlet],
  template: `
    <app-shell [user]="user()" [menuItems]="menuItems()" (logout)="signOut()">
      <router-outlet />
    </app-shell>
    <app-confirm-host />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellLayout {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private signingOut = false;

  protected readonly user = this.session.user;
  protected readonly menuItems = computed(() => {
    const user = this.user();
    return user ? menuFor(user.rol) : [];
  });

  protected signOut(): void {
    if (this.signingOut) return;
    this.signingOut = true;

    this.session
      .signOut()
      .pipe(finalize(() => (this.signingOut = false)))
      .subscribe({
        next: () => void this.router.navigateByUrl(PATHS.signIn, { replaceUrl: true }),
        // The error interceptor already reported it.
        error: () => undefined,
      });
  }
}
