import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { GameMode } from '../../models/common.models';
import { QueueStatus } from '../../models/queue.models';
import { QueueService } from '../../services/queue.service';
import { RealtimeService } from '../../services/realtime.service';
import { getErrorMessages } from '../../utils/api-error';
import { formatDuration, parseUtc } from '../../utils/date';
import { gameModeLabel } from '../../utils/game-mode';

@Component({
  selector: 'app-play',
  imports: [MatButtonModule, MatButtonToggleModule, MatProgressBarModule],
  templateUrl: './play.html',
  styleUrl: './play.scss',
})
export class Play {
  private readonly queueService = inject(QueueService);
  private readonly realtime = inject(RealtimeService);

  protected readonly modes: GameMode[] = ['OneVsOne', 'FiveVsFive'];
  protected readonly gameModeLabel = gameModeLabel;

  protected readonly selectedMode = signal<GameMode>('OneVsOne');
  protected readonly status = signal<QueueStatus | null>(null);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);
  private readonly now = signal(Date.now());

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