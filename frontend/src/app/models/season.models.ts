export interface Season {
  id: string;
  name: string;
  startsAt: string;
  endsAt: string;
  isCurrent: boolean;
}

export interface SeasonLeaderboardEntry {
  rank: number;
  username: string;
  rating: number;
  matchesPlayed: number;
}

export interface CreateSeasonRequest {
  name: string;
  startsAt: string;
  endsAt: string;
}