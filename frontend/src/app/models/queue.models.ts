import { GameMode } from './common.models';

export interface JoinQueueRequest {
  mode: GameMode;
}

export interface QueueStatus {
  mode: GameMode;
  joinedAtUtc: string;
  playersInQueue: number;
}