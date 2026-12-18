import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { SanctionType } from '../models/common.models';
import { RealtimeService } from './realtime.service';

const SANCTION_LABELS: Record<SanctionType, string> = {
  Warning: 'a warning',
  Suspension: 'a suspension',
  Ban: 'a ban',
};

type SnackKind = 'success' | 'error' | 'info';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly snackBar = inject(MatSnackBar);
  private readonly router = inject(Router);
  private readonly realtime = inject(RealtimeService);

  constructor() {
    this.realtime.matchStarted$.subscribe(() =>
      this.show('Your match has started.', 'success', 'Open', '/play'),
    );

    this.realtime.matchCancelled$.subscribe((event) => {
      if (event.penalized) {
        this.show('Match cancelled. You did not accept in time and received a penalty.', 'error');
      } else if (event.requeued) {
        this.show('Match cancelled. You are back in the queue.');
      } else {
        this.show('Match cancelled.');
      }
    });

    this.realtime.matchCompleted$.subscribe((event) => {
      const change = event.ratingChange > 0 ? `+${event.ratingChange}` : `${event.ratingChange}`;
      const kind: SnackKind = event.ratingChange >= 0 ? 'success' : 'info';
      this.show(`Match finished. Rating change: ${change}.`, kind);
    });

    this.realtime.matchDisputed$.subscribe(() =>
      this.show('The reported scores differ. A moderator will review the match.'),
    );

    this.realtime.sanction$.subscribe((event) => {
      const message = `You received ${SANCTION_LABELS[event.type]}: ${event.reason}`;
      this.show(message, 'error', undefined, undefined, 10000);
    });
  }

  private show(
    message: string,
    kind: SnackKind = 'info',
    actionLabel?: string,
    link?: string,
    duration = 6000,
  ): void {
    const reference = this.snackBar.open(message, actionLabel, {
      duration,
      panelClass: `snack-${kind}`,
      horizontalPosition: 'right',
      verticalPosition: 'bottom',
    });

    if (link) {
      reference.onAction().subscribe(() => this.router.navigateByUrl(link));
    }
  }
}