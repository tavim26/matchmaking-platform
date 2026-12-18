import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { SessionService } from '../../services/session.service';

interface Feature {
  icon: string;
  title: string;
  text: string;
}

@Component({
  selector: 'app-home',
  imports: [RouterLink, MatButtonModule, MatIconModule],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {
  protected readonly session = inject(SessionService);

  protected readonly features: Feature[] = [
    {
      icon: 'bolt',
      title: 'Fast queue',
      text: 'Join in one click. The rating window widens the longer you wait, so you are never stuck.',
    },
    {
      icon: 'balance',
      title: 'Fair matches',
      text: 'Players and teams are balanced by Elo rating, in 1v1 and 5v5.',
    },
    {
      icon: 'emoji_events',
      title: 'Seasons and rankings',
      text: 'Climb the seasonal leaderboard and follow your rating history over time.',
    },
  ];
}