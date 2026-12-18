import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { RatingChart } from '../../components/rating-chart/rating-chart';
import { MatchHistoryEntry, PlayerProfile, RatingPoint } from '../../models/player.models';
import { PlayerService } from '../../services/player.service';
import { gameModeLabel } from '../../utils/game-mode';
import { Skeleton } from '../../components/skeleton/skeleton';
import { EmptyState } from '../../components/empty-state/empty-state';
import { CountUp } from '../../components/count-up/count-up';
import { SessionService } from '../../services/session.service';

@Component({
  selector: 'app-profile',
  imports: [
    DatePipe,
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatPaginatorModule,
    MatTableModule,
    RatingChart,
    Skeleton,
    EmptyState,
    CountUp,
  ],
  templateUrl: './profile.html',
  styleUrl: './profile.scss',
})
export class Profile {
  private readonly route = inject(ActivatedRoute);
  private readonly playerService = inject(PlayerService);
  private readonly session = inject(SessionService);

  protected readonly username = signal('');
  protected readonly profile = signal<PlayerProfile | null>(null);
  protected readonly profileError = signal('');

  protected readonly isMe = computed(
    () => this.session.user()?.username.toLowerCase() === this.username().toLowerCase(),
  );

  protected readonly ratingPoints = signal<RatingPoint[]>([]);

  protected readonly matches = signal<MatchHistoryEntry[]>([]);
  protected readonly totalMatches = signal(0);
  protected readonly pageIndex = signal(0);
  protected readonly pageSize = signal(10);
  protected readonly loadingMatches = signal(false);

  protected readonly columns = ['result', 'playedAt', 'mode', 'score', 'ratingChange'];
  protected readonly gameModeLabel = gameModeLabel;

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.username.set(params.get('username') ?? '');
      this.pageIndex.set(0);
      this.loadProfile();
    });
  }

  protected onPage(event: PageEvent): void {
    this.pageIndex.set(event.pageIndex);
    this.pageSize.set(event.pageSize);
    this.loadMatches();
  }

  protected initials(name: string): string {
    return name.slice(0, 2).toUpperCase();
  }

  protected formatChange(change: number | null): string {
    if (change === null) {
      return '-';
    }
    return change > 0 ? `+${change}` : `${change}`;
  }

  private loadProfile(): void {
    this.profile.set(null);
    this.profileError.set('');
    this.ratingPoints.set([]);

    this.playerService.getProfile(this.username()).subscribe({
      next: (profile) => {
        this.profile.set(profile);
        this.loadRatingHistory();
        this.loadMatches();
      },
      error: (error: HttpErrorResponse) => {
        this.profileError.set(
          error.status === 404 ? 'Player not found.' : 'Could not load the profile.',
        );
      },
    });
  }

  private loadRatingHistory(): void {
    this.playerService.getRatingHistory(this.username()).subscribe({
      next: (points) => this.ratingPoints.set(points),
    });
  }

  private loadMatches(): void {
    this.loadingMatches.set(true);

    this.playerService
      .getMatchHistory(this.username(), this.pageIndex() + 1, this.pageSize())
      .subscribe({
        next: (result) => {
          this.matches.set(result.items);
          this.totalMatches.set(result.totalCount);
          this.loadingMatches.set(false);
        },
        error: () => {
          this.matches.set([]);
          this.totalMatches.set(0);
          this.loadingMatches.set(false);
        },
      });
  }
}