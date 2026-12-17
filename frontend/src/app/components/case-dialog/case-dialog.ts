import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { SanctionType } from '../../models/common.models';
import { CaseDetails } from '../../models/moderation.models';
import { ModerationService } from '../../services/moderation.service';
import { getErrorMessages } from '../../utils/api-error';
import { gameModeLabel } from '../../utils/game-mode';
import { reportCategoryLabel } from '../../utils/report-category';
import { sanctionLabel } from '../../utils/sanction';

type Decision = SanctionType | 'Dismiss';

@Component({
  selector: 'app-case-dialog',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  templateUrl: './case-dialog.html',
  styleUrl: './case-dialog.scss',
})
export class CaseDialog {
  private readonly caseId = inject<string>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<CaseDialog>);
  private readonly moderationService = inject(ModerationService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly decisions: Decision[] = ['Warning', 'Suspension', 'Ban', 'Dismiss'];
  protected readonly gameModeLabel = gameModeLabel;
  protected readonly categoryLabel = reportCategoryLabel;
  protected readonly sanctionLabel = sanctionLabel;

  protected readonly form = this.fb.group({
    decision: this.fb.control<Decision>('Warning'),
    suspensionHours: this.fb.control<number | null>(24),
    note: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(500)]],
  });

  protected readonly decision = toSignal(this.form.controls.decision.valueChanges, {
    initialValue: this.form.controls.decision.value,
  });

  protected readonly details = signal<CaseDetails | null>(null);
  protected readonly loadError = signal('');
  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);

  constructor() {
    this.moderationService.getCase(this.caseId).subscribe({
      next: (details) => {
        this.details.set(details);
        this.form.patchValue({
          decision: details.suggested.type,
          suspensionHours: details.suggested.suspensionHours ?? 24,
        });
      },
      error: () => this.loadError.set('Could not load the case.'),
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { decision, suspensionHours, note } = this.form.getRawValue();
    const isSuspension = decision === 'Suspension';

    if (isSuspension && (suspensionHours === null || suspensionHours < 1 || suspensionHours > 720)) {
      this.errors.set(['A suspension needs a duration between 1 and 720 hours.']);
      return;
    }

    this.busy.set(true);
    this.errors.set([]);

    this.moderationService
      .resolveCase(this.caseId, {
        sanction: decision === 'Dismiss' ? null : decision,
        suspensionHours: isSuspension ? suspensionHours : null,
        note: note.trim(),
      })
      .subscribe({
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