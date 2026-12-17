import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MyReports } from '../../models/moderation.models';
import { ReportService } from '../../services/report.service';
import { reportCategoryLabel } from '../../utils/report-category';
import { EmptyState } from '../../components/empty-state/empty-state';
import { Skeleton } from '../../components/skeleton/skeleton';

@Component({
  selector: 'app-reports',
  imports: [DatePipe, RouterLink, Skeleton, EmptyState],
  templateUrl: './reports.html',
  styleUrl: './reports.scss',
})
export class Reports {
  private readonly reportService = inject(ReportService);

  protected readonly reports = signal<MyReports | null>(null);
  protected readonly error = signal('');
  protected readonly categoryLabel = reportCategoryLabel;

  constructor() {
    this.reportService.getMine().subscribe({
      next: (reports) => this.reports.set(reports),
      error: () => this.error.set('Could not load your reports.'),
    });
  }
}