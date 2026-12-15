import { GameMode, MatchStatus, Team } from './common.models';

export interface MatchPlayer {
  username: string;
  rating: number;
  accepted: boolean | null;
}

export interface CurrentMatch {
  matchId: string;
  mode: GameMode;
  status: MatchStatus;
  acceptDeadline: string | null;
  yourTeam: Team;
  team1: MatchPlayer[];
  team2: MatchPlayer[];
}

export interface ScoreRequest {
  team1Score: number;
  team2Score: number;
}

export interface MessageResponse {
  message: string;
}