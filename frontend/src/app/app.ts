import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Toast } from 'primeng/toast';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Toast],
  // The only toast of the application: notices survive navigation.
  template: `
    <p-toast [life]="5000" [breakpoints]="toastBreakpoints" />
    <router-outlet />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  protected readonly toastBreakpoints = {
    '767.98px': { width: 'calc(100vw - 2rem)', right: '1rem', left: 'auto' },
  };
}
