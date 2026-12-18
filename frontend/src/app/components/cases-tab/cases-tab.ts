import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatDialog } from '@angular/material/dialog';
import { CaseStatus, CaseSummary } from '../../models/moderation.models';
import { ModerationService } from '../../services/moderation.service';
import { CaseDialog } from '../case-dialog/case-dialog';
import { EmptyState } from '../empty-state/empty-state';
import { Skeleton } from '../skeleton/skeleton';

@Component({
  selector: 'app-cases-tab',
  imports: [DatePipe, MatButtonModule, MatButtonToggleModule, EmptyState, Skeleton],
  templateUrl: './cases-tab.html',
  styleUrl: './cases-tab.scss',
})
export class CasesTab {
  private readonly moderationService = inject(ModerationService);
  private readonly dialog = inject(MatDialog);

  protected readonly statuses: CaseStatus[] = ['Open', 'Resolved'];
  protected readonly status = signal<CaseStatus>('Open');
  protected readonly cases = signal<CaseSummary[] | null>(null);
  protected readonly error = signal('');

  constructor() {
    this.load();
  }

  protected onStatusChange(status: CaseStatus): void {
    this.status.set(status);
    this.load();
  }

  protected review(summary: CaseSummary): void {
    this.dialog
      .open(CaseDialog, { data: summary.id, width: '680px' })
      .afterClosed()
      .subscribe((resolved) => {
        if (resolved) {
          this.load();
        }
      });
  }

  private load(): void {
    this.error.set('');
    this.cases.set(null);
    this.moderationService.getCases(this.status()).subscribe({
      next: (cases) => this.cases.set(cases),
      error: () => this.error.set('Could not load the cases.'),
    });
  }
}