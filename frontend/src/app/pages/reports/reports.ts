import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { MyReports, ReportCategory } from '../../models/moderation.models';
import { ReportService } from '../../services/report.service';
import { reportCategoryLabel } from '../../utils/report-category';
import { EmptyState } from '../../components/empty-state/empty-state';
import { Skeleton } from '../../components/skeleton/skeleton';

const CATEGORY_ICONS: Record<ReportCategory, string> = {
  Toxicity: 'sentiment_very_dissatisfied',
  Abandonment: 'directions_run',
  Cheating: 'gpp_bad',
  Afk: 'snooze',
};

@Component({
  selector: 'app-reports',
  imports: [DatePipe, RouterLink, MatIconModule, Skeleton, EmptyState],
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

  protected categoryIcon(category: ReportCategory): string {
    return CATEGORY_ICONS[category];
  }

  protected initials(username: string): string {
    return username.slice(0, 2).toUpperCase();
  }

  protected remaining(data: MyReports): number {
    return Math.max(0, data.dailyLimit - data.usedToday);
  }

  protected usedPercent(data: MyReports): number {
    return data.dailyLimit > 0 ? Math.min(100, (data.usedToday / data.dailyLimit) * 100) : 0;
  }
}