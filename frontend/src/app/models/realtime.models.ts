import { GameMode, SanctionType, Team } from './common.models';

export interface MatchFoundEvent {
  matchId: string;
  mode: GameMode;
  acceptDeadline: string;
  yourTeam: Team;
}

export interface MatchStartedEvent {
  matchId: string;
}

export interface MatchCancelledEvent {
  matchId: string;
  requeued: boolean;
  penalized: boolean;
}

export interface MatchCompletedEvent {
  matchId: string;
  team1Score: number;
  team2Score: number;
  winnerTeam: Team;
  ratingChange: number;
}

export interface MatchDisputedEvent {
  matchId: string;
}

export interface SanctionEvent {
  type: SanctionType;
  reason: string;
  createdAt: string;
  expiresAt: string | null;
}