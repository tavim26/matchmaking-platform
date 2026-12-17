import { Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatDividerModule } from '@angular/material/divider';
import { ThemeMode, ThemeService } from './services/theme.service';
import { SessionService } from './services/session.service';

interface NavLink {
  path: string;
  label: string;
  icon: string;
}

interface ThemeOption {
  mode: ThemeMode;
  label: string;
  icon: string;
}

const THEME_OPTIONS: ThemeOption[] = [
  { mode: 'system', label: 'System', icon: 'brightness_auto' },
  { mode: 'light', label: 'Light', icon: 'light_mode' },
  { mode: 'dark', label: 'Dark', icon: 'dark_mode' },
];

@Component({
  selector: 'app-root',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatDividerModule,
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
  host: {
    '(window:scroll)': 'onScroll()',
    '(document:keydown.escape)': 'closeDrawer()',
  },
})
export class App {
  private readonly router = inject(Router);
  protected readonly session = inject(SessionService);
  protected readonly theme = inject(ThemeService);

  protected readonly themeOptions = THEME_OPTIONS;
  protected readonly scrolled = signal(false);
  protected readonly drawerOpen = signal(false);

  protected readonly links = computed<NavLink[]>(() => {
    const links: NavLink[] = [{ path: '/leaderboard', label: 'Leaderboard', icon: 'leaderboard' }];
    if (!this.session.isAdmin()) {
      links.push({ path: '/play', label: 'Play', icon: 'sports_esports' });
    }
    if (this.session.isModerator()) {
      links.push({ path: '/moderation', label: 'Moderation', icon: 'shield' });
    }
    if (this.session.isAdmin()) {
      links.push({ path: '/admin', label: 'Admin', icon: 'admin_panel_settings' });
    }
    return links;
  });

  protected readonly initials = computed(() => {
    const name = this.session.user()?.username ?? '';
    return name.slice(0, 2).toUpperCase();
  });

  protected readonly themeIcon = computed(
    () => THEME_OPTIONS.find((option) => option.mode === this.theme.mode())!.icon,
  );

  constructor() {
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.drawerOpen.set(false));
  }

  protected onScroll(): void {
    this.scrolled.set(window.scrollY > 4);
  }

  protected toggleDrawer(): void {
    this.drawerOpen.update((open) => !open);
  }

  protected closeDrawer(): void {
    this.drawerOpen.set(false);
  }

  protected logout(): void {
    this.closeDrawer();
    this.session.logout();
    this.router.navigateByUrl('/');
  }
}