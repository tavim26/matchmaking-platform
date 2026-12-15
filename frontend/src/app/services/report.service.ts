import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { MessageResponse } from '../models/match.models';
import { CreateReportRequest, MyReports } from '../models/moderation.models';

@Injectable({ providedIn: 'root' })
export class ReportService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/reports`;

  create(request: CreateReportRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(this.baseUrl, request);
  }

  getMine(): Observable<MyReports> {
    return this.http.get<MyReports>(`${this.baseUrl}/mine`);
  }
}