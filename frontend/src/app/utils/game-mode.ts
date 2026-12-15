import { GameMode } from '../models/common.models';

export function gameModeLabel(mode: GameMode): string {
  return mode === 'OneVsOne' ? '1v1' : '5v5';
}