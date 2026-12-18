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
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AdminService } from '../../services/admin.service';
import { SeasonService } from '../../services/season.service';
import { getErrorMessages } from '../../utils/api-error';

const DAY_MS = 24 * 60 * 60 * 1000;

function endAfterStart(group: AbstractControl): ValidationErrors | null {
  const startsOn = group.get('startsOn')?.value;
  const endsOn = group.get('endsOn')?.value;
  return startsOn && endsOn && endsOn < startsOn ? { range: true } : null;
}

@Component({
  selector: 'app-admin',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  templateUrl: './admin.html',
  styleUrl: './admin.scss',
})
export class Admin {
  private readonly seasonService = inject(SeasonService);
  private readonly adminService = inject(AdminService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly seasonForm = this.fb.group(
    {
      name: ['', [Validators.required, Validators.maxLength(64), Validators.pattern(/\S/)]],
      startsOn: ['', Validators.required],
      endsOn: ['', Validators.required],
    },
    { validators: endAfterStart },
  );
  protected readonly seasonBusy = signal(false);
  protected readonly seasonErrors = signal<string[]>([]);

  protected readonly moderatorForm = this.fb.group({
    username: ['', [Validators.required, Validators.pattern(/\S/)]],
  });
  protected readonly moderatorBusy = signal(false);
  protected readonly moderatorErrors = signal<string[]>([]);

  protected createSeason(): void {
    if (this.seasonForm.invalid) {
      this.seasonForm.markAllAsTouched();
      return;
    }

    const { name, startsOn, endsOn } = this.seasonForm.getRawValue();
    // The season starts at 00:00 UTC of the first day and ends at 00:00 UTC after the last day
    const startsAt = new Date(`${startsOn}T00:00:00Z`);
    const endsAt = new Date(new Date(`${endsOn}T00:00:00Z`).getTime() + DAY_MS);

    this.seasonBusy.set(true);
    this.seasonErrors.set([]);

    this.seasonService
      .create({ name: name.trim(), startsAt: startsAt.toISOString(), endsAt: endsAt.toISOString() })
      .subscribe({
        next: (season) => {
          this.snackBar.open(`Season "${season.name}" created.`, undefined, { duration: 5000, panelClass: 'snack-success' });
          this.seasonForm.reset();
          this.seasonBusy.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.seasonErrors.set(getErrorMessages(error));
          this.seasonBusy.set(false);
        },
      });
  }

  protected promote(): void {
    if (this.moderatorForm.invalid) {
      this.moderatorForm.markAllAsTouched();
      return;
    }

    this.moderatorBusy.set(true);
    this.moderatorErrors.set([]);

    this.adminService.promoteToModerator(this.moderatorForm.controls.username.value.trim()).subscribe({
      next: (response) => {
        this.snackBar.open(response.message, undefined, { duration: 5000, panelClass: 'snack-success' });
        this.moderatorForm.reset();
        this.moderatorBusy.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.moderatorErrors.set(getErrorMessages(error));
        this.moderatorBusy.set(false);
      },
    });
  }
}