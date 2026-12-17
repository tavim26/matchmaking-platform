import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ReportCategory } from '../../models/moderation.models';
import { ReportService } from '../../services/report.service';
import { getErrorMessages } from '../../utils/api-error';
import { REPORT_CATEGORIES, reportCategoryLabel } from '../../utils/report-category';

export interface ReportPlayerDialogData {
  matchId: string;
  players: string[];
}

@Component({
  selector: 'app-report-player-dialog',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  templateUrl: './report-player-dialog.html',
  styleUrl: './report-player-dialog.scss',
})
export class ReportPlayerDialog {
  protected readonly data = inject<ReportPlayerDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<ReportPlayerDialog>);
  private readonly reportService = inject(ReportService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly categories = REPORT_CATEGORIES;
  protected readonly categoryLabel = reportCategoryLabel;

  protected readonly form = this.fb.group({
    player: [this.data.players.length === 1 ? this.data.players[0] : '', [Validators.required]],
    category: this.fb.control<ReportCategory | null>(null, [Validators.required]),
    description: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(500)]],
  });

  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { player, category, description } = this.form.getRawValue();
    if (category === null) {
      return;
    }

    this.busy.set(true);
    this.errors.set([]);

    this.reportService
      .create({
        matchId: this.data.matchId,
        reportedUsername: player,
        category,
        description: description.trim(),
      })
      .subscribe({
        next: () => {
          this.snackBar.open('Report submitted. Thank you.', undefined, { duration: 5000, panelClass: 'snack-success' });
          this.dialogRef.close(true);
        },
        error: (error: HttpErrorResponse) => {
          this.errors.set(getErrorMessages(error));
          this.busy.set(false);
        },
      });
  }
}