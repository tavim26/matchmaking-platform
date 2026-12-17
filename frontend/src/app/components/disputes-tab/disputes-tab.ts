import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { Dispute } from '../../models/moderation.models';
import { ModerationService } from '../../services/moderation.service';
import { gameModeLabel } from '../../utils/game-mode';
import { ResolveDisputeDialog } from '../resolve-dispute-dialog/resolve-dispute-dialog';
import { EmptyState } from '../empty-state/empty-state';
import { Skeleton } from '../skeleton/skeleton';

@Component({
  selector: 'app-disputes-tab',
  imports: [DatePipe, MatButtonModule, EmptyState, Skeleton],
  templateUrl: './disputes-tab.html',
})
export class DisputesTab {
  private readonly moderationService = inject(ModerationService);
  private readonly dialog = inject(MatDialog);

  protected readonly disputes = signal<Dispute[] | null>(null);
  protected readonly error = signal('');
  protected readonly gameModeLabel = gameModeLabel;

  constructor() {
    this.load();
  }

  protected resolve(dispute: Dispute): void {
    this.dialog
      .open(ResolveDisputeDialog, { data: dispute, width: '560px' })
      .afterClosed()
      .subscribe((resolved) => {
        if (resolved) {
          this.load();
        }
      });
  }

  private load(): void {
    this.error.set('');
    this.moderationService.getDisputes().subscribe({
      next: (disputes) => this.disputes.set(disputes),
      error: () => this.error.set('Could not load the disputes.'),
    });
  }
}