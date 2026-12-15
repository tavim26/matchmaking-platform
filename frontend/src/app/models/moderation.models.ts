import { GameMode, MatchStatus, SanctionType, Team } from './common.models';

export type ReportCategory = 'Toxicity' | 'Abandonment' | 'Cheating' | 'Afk';

export interface CreateReportRequest {
  matchId: string;
  reportedUsername: string;
  category: ReportCategory;
  description: string;
}

export interface MyReport {
  id: string;
  matchId: string;
  reportedUsername: string;
  category: ReportCategory;
  description: string;
  createdAt: string;
}

export interface MyReports {
  usedToday: number;
  dailyLimit: number;
  items: MyReport[];
}

export interface DisputeScoreReport {
  team: Team;
  reportedBy: string;
  team1Score: number;
  team2Score: number;
  createdAt: string;
}

export interface Dispute {
  matchId: string;
  mode: GameMode;
  createdAt: string;
  reports: DisputeScoreReport[];
  team1: string[];
  team2: string[];
}

export type CaseStatus = 'Open' | 'Resolved';

export interface CaseSummary {
  id: string;
  username: string;
  createdAt: string;
  reportCount: number;
  distinctReporters: number;
}

export interface CasePlayer {
  username: string;
  rating: number;
  matchesPlayed: number;
  wins: number;
  isBanned: boolean;
  suspendedUntil: string | null;
}

export interface CaseReport {
  reporter: string;
  category: ReportCategory;
  description: string;
  matchId: string;
  createdAt: string;
}

export interface CaseMatch {
  matchId: string;
  mode: GameMode;
  status: MatchStatus;
  team1Score: number | null;
  team2Score: number | null;
  completedAt: string | null;
}

export interface Sanction {
  type: SanctionType;
  reason: string;
  createdAt: string;
  expiresAt: string | null;
}

export interface SuggestedSanction {
  type: SanctionType;
  suspensionHours: number | null;
}

export interface CaseDetails {
  id: string;
  status: CaseStatus;
  createdAt: string;
  player: CasePlayer;
  reports: CaseReport[];
  matches: CaseMatch[];
  previousSanctions: Sanction[];
  suggested: SuggestedSanction;
}

export interface ResolveCaseRequest {
  sanction: SanctionType | null;
  suspensionHours: number | null;
  note: string;
}

export interface ResolveCaseResponse {
  message: string;
  sanction: Sanction | null;
}