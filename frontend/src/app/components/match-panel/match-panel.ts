import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { CurrentMatch } from '../../models/match.models';
import { MatchService } from '../../services/match.service';
import { SessionService } from '../../services/session.service';
import { getErrorMessages } from '../../utils/api-error';
import { gameModeLabel } from '../../utils/game-mode';
import { ReportPlayerDialog } from '../report-player-dialog/report-player-dialog';

function notDraw(group: AbstractControl): ValidationErrors | null {
  const yourScore = group.get('yourScore')?.value;
  const opponentScore = group.get('opponentScore')?.value;
  return yourScore !== null && opponentScore !== null && yourScore === opponentScore
    ? { draw: true }
    : null;
}

@Component({
  selector: 'app-match-panel',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatMenuModule,
  ],
  templateUrl: './match-panel.html',
  styleUrl: './match-panel.scss',
})
export class MatchPanel {
  readonly match = input.required<CurrentMatch>();

  private readonly fb = inject(NonNullableFormBuilder);
  private readonly matchService = inject(MatchService);
  private readonly session = inject(SessionService);
  private readonly dialog = inject(MatDialog);

  protected readonly gameModeLabel = gameModeLabel;

  protected readonly form = this.fb.group(
    {
      yourScore: this.fb.control<number | null>(null, [
        Validators.required,
        Validators.min(0),
        Validators.max(1000),
      ]),
      opponentScore: this.fb.control<number | null>(null, [
        Validators.required,
        Validators.min(0),
        Validators.max(1000),
      ]),
    },
    { validators: notDraw },
  );

  protected readonly username = computed(() => this.session.user()?.username ?? '');

  protected readonly myTeam = computed(() =>
    this.match().yourTeam === 'Team1' ? this.match().team1 : this.match().team2,
  );
  protected readonly opponents = computed(() =>
    this.match().yourTeam === 'Team1' ? this.match().team2 : this.match().team1,
  );

  protected readonly reporters = computed(() => {
    const players = this.myTeam();
    const highest = Math.max(...players.map((player) => player.rating));
    return players.filter((player) => player.rating === highest).map((player) => player.username);
  });
  protected readonly canReport = computed(() => this.reporters().includes(this.username()));

  protected readonly busy = signal(false);
  protected readonly reportedMessage = signal('');
  protected readonly errors = signal<string[]>([]);

  protected initials(username: string): string {
    return username.slice(0, 2).toUpperCase();
  }

  protected reportPlayer(username: string): void {
    this.dialog.open(ReportPlayerDialog, {
      data: { matchId: this.match().matchId, players: [username] },
      width: '440px',
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { yourScore, opponentScore } = this.form.getRawValue();
    if (yourScore === null || opponentScore === null) {
      return;
    }

    const isTeam1 = this.match().yourTeam === 'Team1';
    const request = {
      team1Score: isTeam1 ? yourScore : opponentScore,
      team2Score: isTeam1 ? opponentScore : yourScore,
    };

    this.busy.set(true);
    this.errors.set([]);

    this.matchService.reportScore(this.match().matchId, request).subscribe({
      next: (response) => {
        this.reportedMessage.set(response.message);
        this.busy.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.errors.set(getErrorMessages(error));
        this.busy.set(false);
      },
    });
  }
}