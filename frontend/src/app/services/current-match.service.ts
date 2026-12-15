import { Injectable, effect, inject, signal, untracked } from '@angular/core';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { merge } from 'rxjs';
import { AcceptMatchDialog } from '../components/accept-match-dialog/accept-match-dialog';
import { CurrentMatch } from '../models/match.models';
import { MatchService } from './match.service';
import { RealtimeService } from './realtime.service';
import { SessionService } from './session.service';

@Injectable({ providedIn: 'root' })
export class CurrentMatchService {
  private readonly session = inject(SessionService);
  private readonly realtime = inject(RealtimeService);
  private readonly matchService = inject(MatchService);
  private readonly dialog = inject(MatDialog);

  private readonly matchState = signal<CurrentMatch | null>(null);
  private dialogRef: MatDialogRef<AcceptMatchDialog> | null = null;

  readonly match = this.matchState.asReadonly();

  constructor() {
    effect(() => {
      if (this.session.isLoggedIn()) {
        untracked(() => this.refresh());
      } else {
        this.matchState.set(null);
      }
    });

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