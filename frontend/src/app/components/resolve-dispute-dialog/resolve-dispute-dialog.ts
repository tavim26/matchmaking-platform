import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Dispute, DisputeScoreReport } from '../../models/moderation.models';
import { ModerationService } from '../../services/moderation.service';
import { getErrorMessages } from '../../utils/api-error';
import { gameModeLabel } from '../../utils/game-mode';

function notDraw(group: AbstractControl): ValidationErrors | null {
  const team1Score = group.get('team1Score')?.value;
  const team2Score = group.get('team2Score')?.value;
  return team1Score !== null && team2Score !== null && team1Score === team2Score
    ? { draw: true }
    : null;
}

@Component({
  selector: 'app-resolve-dispute-dialog',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  templateUrl: './resolve-dispute-dialog.html',
  styleUrl: './resolve-dispute-dialog.scss',
})
export class ResolveDisputeDialog {
  protected readonly dispute = inject<Dispute>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<ResolveDisputeDialog>);
  private readonly moderationService = inject(ModerationService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly modeLabel = gameModeLabel(this.dispute.mode);

  protected readonly form = this.fb.group(
    {
      team1Score: this.fb.control<number | null>(null, [
        Validators.required,
        Validators.min(0),
        Validators.max(1000),
      ]),
      team2Score: this.fb.control<number | null>(null, [
        Validators.required,
        Validators.min(0),
        Validators.max(1000),
      ]),
    },
    { validators: notDraw },
  );

  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);

  protected useReport(report: DisputeScoreReport): void {
    this.form.patchValue({ team1Score: report.team1Score, team2Score: report.team2Score });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { team1Score, team2Score } = this.form.getRawValue();
    if (team1Score === null || team2Score === null) {
      return;
    }

    this.busy.set(true);
    this.errors.set([]);

    this.moderationService.resolveDispute(this.dispute.matchId, { team1Score, team2Score }).subscribe({
      next: (response) => {
        this.snackBar.open(response.message, undefined, { duration: 5000, panelClass: 'snack-success' });
        this.dialogRef.close(true);
      },
      error: (error: HttpErrorResponse) => {
        this.errors.set(getErrorMessages(error));
        this.busy.set(false);
      },
    });
  }
}