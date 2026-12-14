import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { SessionService } from './services/session.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatButtonModule],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly router = inject(Router);
  protected readonly session = inject(SessionService);

  protected readonly links = [
    { path: '/leaderboard', label: 'Leaderboard' },
    { path: '/play', label: 'Play' },
  ];

  protected logout(): void {
    this.session.logout();
    this.router.navigateByUrl('/');
  }
}