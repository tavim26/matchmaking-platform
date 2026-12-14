import { Component, inject, signal } from '@angular/core';
import { JsonPipe } from '@angular/common';
import { PlayerService } from '../../services/player.service';
import { PagedResult } from '../../models/common.models';
import { LeaderboardEntry } from '../../models/player.models';

@Component({
  selector: 'app-leaderboard',
  imports: [JsonPipe],
  templateUrl: './leaderboard.html',
  styleUrl: './leaderboard.scss',
})
export class Leaderboard {
  private readonly playerService = inject(PlayerService);

  protected readonly result = signal<PagedResult<LeaderboardEntry> | null>(null);
  protected readonly error = signal('');

  constructor() {
    this.playerService.getLeaderboard().subscribe({
      next: (data) => this.result.set(data),
      error: () => this.error.set('Could not load the leaderboard.'),
    });
  }
}