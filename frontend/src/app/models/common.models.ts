export type GameMode = 'OneVsOne' | 'FiveVsFive';

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}