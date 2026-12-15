import { ReportCategory } from '../models/moderation.models';

export const REPORT_CATEGORIES: ReportCategory[] = ['Toxicity', 'Abandonment', 'Cheating', 'Afk'];

const LABELS: Record<ReportCategory, string> = {
  Toxicity: 'Toxicity',
  Abandonment: 'Abandonment',
  Cheating: 'Suspected cheating',
  Afk: 'AFK',
};

export function reportCategoryLabel(category: ReportCategory): string {
  return LABELS[category];
}