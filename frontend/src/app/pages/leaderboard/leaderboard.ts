import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable, debounceTime, distinctUntilChanged, map } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { EmptyState } from '../../components/empty-state/empty-state';
import { Skeleton } from '../../components/skeleton/skeleton';
import { PagedResult } from '../../models/common.models';
import { Season } from '../../models/season.models';
import { PlayerService } from '../../services/player.service';
import { SeasonService } from '../../services/season.service';
import { SessionService } from '../../services/session.service';

interface LeaderboardRow {
  rank: number;
  username: string;
  rating: number;
  matchesPlayed?: number;
}

@Component({
  selector: 'app-leaderboard',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatSelectModule,
    MatTableModule,
    Skeleton,
    EmptyState,
  ],
  templateUrl: './leaderboard.html',
  styleUrl: './leaderboard.scss',
})
export class Leaderboard {
  private readonly playerService = inject(PlayerService);
  private readonly seasonService = inject(SeasonService);
  private readonly session = inject(SessionService);

  protected readonly searchControl = new FormControl('', { nonNullable: true });

  protected readonly seasons = signal<Season[]>([]);
  protected readonly seasonId = signal('');
  protected readonly search = signal('');
  protected readonly pageIndex = signal(0);
  protected readonly pageSize = signal(20);

  protected readonly rows = signal<LeaderboardRow[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(false);
  protected readonly error = signal('');

  protected readonly currentUsername = computed(() => this.session.user()?.username ?? '');

  protected readonly columns = computed(() =>
    this.seasonId()
      ? ['rank', 'username', 'rating', 'matchesPlayed']
      : ['rank', 'username', 'rating'],
  );

  /** Top 3 shown as a podium, only on the first page and without a search. */
  protected readonly podium = computed(() =>
    this.pageIndex() === 0 && !this.search() ? this.rows().slice(0, 3) : [],
  );

  /** The podium players are not repeated in the table. */
  protected readonly tableRows = computed(() => this.rows().slice(this.podium().length));

  constructor() {
    this.seasonService.list().subscribe({
      next: (seasons) => this.seasons.set(seasons),
    });

    // Live search: waits until the user stops typing for 300 ms
    this.searchControl.valueChanges
      .pipe(
        map((value) => value.trim()),
        debounceTime(300),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((value) => {
        this.search.set(value);
        this.pageIndex.set(0);
        this.load();
      });

    this.load();
  }

  protected initials(username: string): string {
    return username.slice(0, 2).toUpperCase();
  }

  protected onSeasonChange(seasonId: string): void {
    this.seasonId.set(seasonId);
    this.pageIndex.set(0);
    this.load();
  }

  protected onClearSearch(): void {
    this.searchControl.setValue('');
  }

  protected onPage(event: PageEvent): void {
    this.pageIndex.set(event.pageIndex);
    this.pageSize.set(event.pageSize);
    this.load();
  }

  private load(): void {
    this.loading.set(true);
    this.error.set('');

    const page = this.pageIndex() + 1;
    const seasonId = this.seasonId();

    const request$: Observable<PagedResult<LeaderboardRow>> = seasonId
      ? this.seasonService.getLeaderboard(seasonId, page, this.pageSize(), this.search())
      : this.playerService.getLeaderboard(page, this.pageSize(), this.search());

    request$.subscribe({
      next: (result) => {
        this.rows.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load the leaderboard.');
        this.loading.set(false);
      },
    });
  }
}