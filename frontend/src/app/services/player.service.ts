import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from '../models/common.models';
import {
  LeaderboardEntry,
  MatchHistoryEntry,
  PlayerProfile,
  RatingPoint,
} from '../models/player.models';

@Injectable({ providedIn: 'root' })
export class PlayerService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/players`;

  getProfile(username: string): Observable<PlayerProfile> {
    return this.http.get<PlayerProfile>(`${this.baseUrl}/${encodeURIComponent(username)}`);
  }

  getRatingHistory(username: string, limit = 100): Observable<RatingPoint[]> {
    const params = new HttpParams().set('limit', limit);
    return this.http.get<RatingPoint[]>(
      `${this.baseUrl}/${encodeURIComponent(username)}/rating-history`,
      { params },
    );
  }

  getMatchHistory(
    username: string,
    page = 1,
    pageSize = 20,
  ): Observable<PagedResult<MatchHistoryEntry>> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<MatchHistoryEntry>>(
      `${this.baseUrl}/${encodeURIComponent(username)}/matches`,
      { params },
    );
  }

  getLeaderboard(
    page = 1,
    pageSize = 20,
    search = '',
  ): Observable<PagedResult<LeaderboardEntry>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<PagedResult<LeaderboardEntry>>(`${this.baseUrl}/leaderboard`, {
      params,
    });
  }
}