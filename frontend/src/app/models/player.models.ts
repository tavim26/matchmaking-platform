import { GameMode } from './common.models';

export interface PlayerProfile {
  id: string;
  username: string;
  rating: number;
  rank: number;
  createdAt: string;
  matchesPlayed: number;
  wins: number;
  winRate: number;
}

export interface RatingPoint {
  at: string;
  rating: number;
  change: number;
  mode: GameMode;
}

export interface LeaderboardEntry {
  rank: number;
  username: string;
  rating: number;
}

export interface MatchHistoryEntry {
  matchId: string;
  mode: GameMode;
  playedAt: string;
  won: boolean;
  teamScore: number;
  opponentScore: number;
  ratingChange: number | null;
}