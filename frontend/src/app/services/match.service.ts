import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, of, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { CurrentMatch, MessageResponse, ScoreRequest } from '../models/match.models';

@Injectable({ providedIn: 'root' })
export class MatchService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/matches`;

  getCurrent(): Observable<CurrentMatch | null> {
    return this.http.get<CurrentMatch>(`${this.baseUrl}/current`).pipe(
      catchError((error: HttpErrorResponse) =>
        error.status === 404 ? of(null) : throwError(() => error),
      ),
    );
  }

  accept(matchId: string): Observable<unknown> {
    return this.http.post(`${this.baseUrl}/${matchId}/accept`, {});
  }

  decline(matchId: string): Observable<unknown> {
    return this.http.post(`${this.baseUrl}/${matchId}/decline`, {});
  }

  reportScore(matchId: string, request: ScoreRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(`${this.baseUrl}/${matchId}/report`, request);
  }
}