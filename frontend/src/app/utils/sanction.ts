import { SanctionType } from '../models/common.models';

export function sanctionLabel(type: SanctionType, suspensionHours: number | null = null): string {
  if (type === 'Suspension') {
    return suspensionHours ? `Suspension (${suspensionHours} h)` : 'Suspension';
  }
  return type;
}