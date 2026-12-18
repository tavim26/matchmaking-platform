import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { CurrentMatch } from '../../models/match.models';
import { MatchService } from '../../services/match.service';
import { getErrorMessages } from '../../utils/api-error';
import { parseUtc } from '../../utils/date';
import { gameModeLabel } from '../../utils/game-mode';

const ACCEPT_WINDOW_SECONDS = 20;

@Component({
  selector: 'app-accept-match-dialog',
  imports: [MatButtonModule, MatDialogModule, MatIconModule],
  templateUrl: './accept-match-dialog.html',
  styleUrl: './accept-match-dialog.scss',
})
export class AcceptMatchDialog {
  private readonly match = inject<CurrentMatch>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<AcceptMatchDialog>);
  private readonly matchService = inject(MatchService);

  private readonly deadline = this.match.acceptDeadline
    ? parseUtc(this.match.acceptDeadline)
    : Date.now();
  private readonly now = signal(Date.now());

  protected readonly modeLabel = gameModeLabel(this.match.mode);
  protected readonly playerCount = this.match.team1.length + this.match.team2.length;

  protected readonly secondsLeft = computed(() =>
    Math.max(0, Math.ceil((this.deadline - this.now()) / 1000)),
  );
  protected readonly progress = computed(() =>
    Math.min(100, (this.secondsLeft() / ACCEPT_WINDOW_SECONDS) * 100),
  );
  /** Circumference of the countdown ring (r = 52). */
  protected readonly ringLength = 2 * Math.PI * 52;
  protected readonly ringOffset = computed(() => this.ringLength * (1 - this.progress() / 100));
  protected readonly urgent = computed(() => this.secondsLeft() <= 5);

  protected readonly accepted = signal(false);
  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);

  constructor() {
    interval(250)
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.now.set(Date.now()));
  }

  protected accept(): void {
    this.busy.set(true);
    this.errors.set([]);

    this.matchService.accept(this.match.matchId).subscribe({
      next: () => {
        this.accepted.set(true);
        this.busy.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.errors.set(getErrorMessages(error));
        this.busy.set(false);
      },
    });
  }

  protected decline(): void {
    this.busy.set(true);
    this.errors.set([]);

    this.matchService.decline(this.match.matchId).subscribe({
      next: () => this.dialogRef.close(),
      error: (error: HttpErrorResponse) => {
        this.errors.set(getErrorMessages(error));
        this.busy.set(false);
      },
    });
  }
}