import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, of, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { GameMode } from '../models/common.models';
import { JoinQueueRequest, QueueStatus } from '../models/queue.models';

@Injectable({ providedIn: 'root' })
export class QueueService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/queue`;

  join(mode: GameMode): Observable<unknown> {
    const request: JoinQueueRequest = { mode };
    return this.http.post(`${this.baseUrl}/join`, request);
  }

  leave(): Observable<unknown> {
    return this.http.post(`${this.baseUrl}/leave`, {});
  }

  getStatus(): Observable<QueueStatus | null> {
    return this.http.get<QueueStatus>(`${this.baseUrl}/status`).pipe(
      catchError((error: HttpErrorResponse) =>
        error.status === 404 ? of(null) : throwError(() => error),
      ),
    );
  }
}