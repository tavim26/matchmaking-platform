export type GameMode = 'OneVsOne' | 'FiveVsFive';

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export type Team = 'Team1' | 'Team2';

export type SanctionType = 'Warning' | 'Suspension' | 'Ban';

export type MatchStatus = 'PendingAcceptance' | 'InProgress' | 'Completed' | 'Disputed' | 'Cancelled';