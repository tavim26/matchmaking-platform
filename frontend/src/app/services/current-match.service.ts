import { Injectable, effect, inject, signal, untracked } from '@angular/core';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { merge } from 'rxjs';
import { AcceptMatchDialog } from '../components/accept-match-dialog/accept-match-dialog';
import { Team } from '../models/common.models';
import { CurrentMatch } from '../models/match.models';
import { MatchService } from './match.service';
import { RealtimeService } from './realtime.service';
import { SessionService } from './session.service';

interface MatchContext {
  matchId: string;
  yourTeam: Team | null;
  players: string[];
}

export type MatchOutcome =
  | ({
      kind: 'completed';
      team1Score: number;
      team2Score: number;
      winnerTeam: Team;
      ratingChange: number;
    } & MatchContext)
  | ({ kind: 'disputed' } & MatchContext);

@Injectable({ providedIn: 'root' })
export class CurrentMatchService {
  private readonly session = inject(SessionService);
  private readonly realtime = inject(RealtimeService);
  private readonly matchService = inject(MatchService);
  private readonly dialog = inject(MatDialog);

  private readonly matchState = signal<CurrentMatch | null>(null);
  private readonly outcomeState = signal<MatchOutcome | null>(null);
  private dialogRef: MatDialogRef<AcceptMatchDialog> | null = null;

  readonly match = this.matchState.asReadonly();
  readonly outcome = this.outcomeState.asReadonly();

  constructor() {
    effect(() => {
      if (this.session.isLoggedIn()) {
        untracked(() => this.refresh());
      } else {
        this.matchState.set(null);
        this.outcomeState.set(null);
      }
    });

    this.realtime.matchFound$.subscribe(() => this.outcomeState.set(null));

    this.realtime.matchCompleted$.subscribe((event) =>
      this.outcomeState.set({
        kind: 'completed',
        ...this.captureContext(event.matchId),
        team1Score: event.team1Score,
        team2Score: event.team2Score,
        winnerTeam: event.winnerTeam,
        ratingChange: event.ratingChange,
      }),
    );

    this.realtime.matchDisputed$.subscribe((event) =>
      this.outcomeState.set({ kind: 'disputed', ...this.captureContext(event.matchId) }),
    );

    merge(
      this.realtime.matchFound$,
      this.realtime.matchStarted$,
      this.realtime.matchCancelled$,
      this.realtime.matchCompleted$,
      this.realtime.matchDisputed$,
    ).subscribe(() => this.refresh());

    effect(() => {
      const match = this.match();
      untracked(() => this.syncAcceptDialog(match));
    });
  }

  refresh(): void {
    this.matchService.getCurrent().subscribe({
      next: (match) => this.matchState.set(match),
    });
  }

  clearOutcome(): void {
    this.outcomeState.set(null);
  }

  private captureContext(matchId: string): MatchContext {
    const match = this.matchState();
    if (match && match.matchId === matchId) 
    {
      const me = this.session.user()?.username;
      const players = [...match.team1, ...match.team2]
        .map((player) => player.username)
        .filter((username) => username !== me);

      return { matchId, yourTeam: match.yourTeam, players };
    }

    const previous = this.outcomeState();
    if (previous && previous.matchId === matchId) {
      return { matchId, yourTeam: previous.yourTeam, players: previous.players };
    }

    return { matchId, yourTeam: null, players: [] };
  }

  
  private syncAcceptDialog(match: CurrentMatch | null): void {
    const pending = match?.status === 'PendingAcceptance' ? match : null;

    if (pending && !this.dialogRef) {
      this.dialogRef = this.dialog.open(AcceptMatchDialog, {
        data: pending,
        disableClose: true,
        width: '380px',
      });
      this.dialogRef.afterClosed().subscribe(() => (this.dialogRef = null));
    } else if (!pending && this.dialogRef) {
      this.dialogRef.close();
    }
  }
}