import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

import { SessionUser } from '../../../core/auth/session.models';
import { MenuItem } from '../../../core/constants/navigation';
import { TEXTS } from '../../../core/constants/texts';

@Component({
  selector: 'app-shell',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './app-shell.html',
  styleUrl: './app-shell.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(keydown.escape)': 'onEscape()' },
})
export class AppShell {
  readonly user = input.required<SessionUser | null>();
  readonly menuItems = input.required<MenuItem[]>();
  readonly logout = output<void>();

  protected readonly texts = TEXTS;
  protected readonly menuOpen = signal(false);
  private readonly menuToggle = viewChild.required<ElementRef<HTMLButtonElement>>('menuToggle');

  // Hiding the menu removes the focused element, so focus has to be moved somewhere first.
  protected closeMenu(focusTarget: HTMLElement): void {
    this.menuOpen.set(false);
    focusTarget.focus();
  }

  protected onEscape(): void {
    if (this.menuOpen()) {
      this.closeMenu(this.menuToggle().nativeElement);
    }
  }

  protected skipToContent(event: Event, content: HTMLElement): void {
    // A plain fragment link would be resolved against <base href> and leave the page.
    event.preventDefault();
    content.focus();
  }
}
