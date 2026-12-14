import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult } from '../models/common.models';
import {
  CreateSeasonRequest,
  Season,
  SeasonLeaderboardEntry,
} from '../models/season.models';

@Injectable({ providedIn: 'root' })
export class SeasonService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/seasons`;

  list(): Observable<Season[]> {
    return this.http.get<Season[]>(this.baseUrl);
  }

  getLeaderboard(
    seasonId: string,
    page = 1,
    pageSize = 20,
    search = '',
  ): Observable<PagedResult<SeasonLeaderboardEntry>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<PagedResult<SeasonLeaderboardEntry>>(
      `${this.baseUrl}/${seasonId}/leaderboard`,
      { params },
    );
  }

  create(request: CreateSeasonRequest): Observable<Season> {
    return this.http.post<Season>(this.baseUrl, request);
  }
}