import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { interval } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { GameMode } from '../../models/common.models';
import { QueueStatus } from '../../models/queue.models';
import { MatchPanel } from '../../components/match-panel/match-panel';
import { CurrentMatchService } from '../../services/current-match.service';
import { QueueService } from '../../services/queue.service';
import { RealtimeService } from '../../services/realtime.service';
import { SessionService } from '../../services/session.service';
import { getErrorMessages } from '../../utils/api-error';
import { formatDuration, parseUtc } from '../../utils/date';
import { gameModeLabel } from '../../utils/game-mode';
import { MatDialog } from '@angular/material/dialog';
import { ReportPlayerDialog } from '../../components/report-player-dialog/report-player-dialog';
import { Skeleton } from '../../components/skeleton/skeleton';
import { CountUp } from '../../components/count-up/count-up';

interface ModeInfo {
  icon: string;
  title: string;
  text: string;
}

const MODE_INFO: Record<GameMode, ModeInfo> = {
  OneVsOne: { icon: 'person', title: 'Duel', text: 'Just you against one opponent.' },
  FiveVsFive: { icon: 'groups', title: 'Team', text: 'Two balanced teams of five.' },
};

@Component({
  selector: 'app-play',
  imports: [RouterLink, MatButtonModule, MatIconModule, MatchPanel, Skeleton, CountUp],
  templateUrl: './play.html',
  styleUrl: './play.scss',
})


export class Play {
  private readonly queueService = inject(QueueService);
  private readonly realtime = inject(RealtimeService);
  private readonly currentMatch = inject(CurrentMatchService);
  private readonly session = inject(SessionService);
  private readonly dialog = inject(MatDialog);

  protected readonly modes: GameMode[] = ['OneVsOne', 'FiveVsFive'];
  protected readonly gameModeLabel = gameModeLabel;
  protected readonly modeInfo = MODE_INFO;

  protected readonly selectedMode = signal<GameMode>('OneVsOne');
  protected readonly status = signal<QueueStatus | null>(null);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);
  private readonly now = signal(Date.now());

  protected readonly activeMatch = computed(() => {
    const match = this.currentMatch.match();
    return match?.status === 'InProgress' ? match : null;
  });
  protected readonly outcome = this.currentMatch.outcome;
  protected readonly username = computed(() => this.session.user()?.username ?? '');

  protected readonly outcomeWon = computed(() => {
    const outcome = this.outcome();
    return outcome?.kind === 'completed' && outcome.yourTeam !== null
      ? outcome.winnerTeam === outcome.yourTeam
      : null;
  });
  protected readonly outcomeScore = computed(() => {
    const outcome = this.outcome();
    if (outcome?.kind !== 'completed') {
      return '';
    }
    return outcome.yourTeam === 'Team2'
      ? `${outcome.team2Score} - ${outcome.team1Score}`
      : `${outcome.team1Score} - ${outcome.team2Score}`;
  });

  protected readonly waitedLabel = computed(() => {
    const status = this.status();
    if (!status) {
      return '00:00';
    }
    return formatDuration((this.now() - parseUtc(status.joinedAtUtc)) / 1000);
  });

  constructor() {
    this.refreshStatus();

    interval(1000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.now.set(Date.now()));

    interval(5000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        if (this.status()) {
          this.refreshStatus();
        }
      });

    this.realtime.matchFound$.pipe(takeUntilDestroyed()).subscribe(() => this.status.set(null));
    this.realtime.matchCancelled$.pipe(takeUntilDestroyed()).subscribe(() => this.refreshStatus());
  }

  protected formatChange(change: number): string {
    return change > 0 ? `+${change}` : `${change}`;
  }

  protected reportPlayer(): void {
    const outcome = this.outcome();
    if (!outcome) {
      return;
    }
    this.dialog.open(ReportPlayerDialog, {
      data: { matchId: outcome.matchId, players: outcome.players },
      width: '440px',
    });
  }

  protected dismissOutcome(): void {
    this.currentMatch.clearOutcome();
  }

  protected join(): void {
    this.busy.set(true);
    this.errors.set([]);

    this.queueService.join(this.selectedMode()).subscribe({
      next: () => {
        this.busy.set(false);
        this.refreshStatus();
      },
      error: (error: HttpErrorResponse) => {
        this.errors.set(getErrorMessages(error));
        this.busy.set(false);
      },
    });
  }

  protected leave(): void {
    this.busy.set(true);
    this.errors.set([]);

    this.queueService.leave().subscribe({
      next: () => {
        this.status.set(null);
        this.busy.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.errors.set(getErrorMessages(error));
        this.busy.set(false);
        this.refreshStatus();
      },
    });
  }

  private refreshStatus(): void {
    this.queueService.getStatus().subscribe({
      next: (status) => {
        this.status.set(status);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }
}