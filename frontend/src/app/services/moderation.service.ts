import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { MessageResponse, ScoreRequest } from '../models/match.models';
import {
  CaseDetails,
  CaseStatus,
  CaseSummary,
  Dispute,
  ResolveCaseRequest,
  ResolveCaseResponse,
} from '../models/moderation.models';

@Injectable({ providedIn: 'root' })
export class ModerationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/moderation`;

  getDisputes(): Observable<Dispute[]> {
    return this.http.get<Dispute[]>(`${this.baseUrl}/disputes`);
  }

  resolveDispute(matchId: string, request: ScoreRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(`${this.baseUrl}/disputes/${matchId}/resolve`, request);
  }

  getCases(status: CaseStatus): Observable<CaseSummary[]> {
    const params = new HttpParams().set('status', status);
    return this.http.get<CaseSummary[]>(`${this.baseUrl}/cases`, { params });
  }

  getCase(caseId: string): Observable<CaseDetails> {
    return this.http.get<CaseDetails>(`${this.baseUrl}/cases/${caseId}`);
  }

  resolveCase(caseId: string, request: ResolveCaseRequest): Observable<ResolveCaseResponse> {
    return this.http.post<ResolveCaseResponse>(`${this.baseUrl}/cases/${caseId}/resolve`, request);
  }
}