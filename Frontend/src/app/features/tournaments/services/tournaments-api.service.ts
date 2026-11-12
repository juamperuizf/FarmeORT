import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import {
  ChangeTournamentStatusRequest,
  CreateTournamentRequest,
  TournamentDetailResponse,
  TournamentQuery,
  TournamentResponse,
  UpdateTournamentRequest,
} from '../models/tournament.model';

@Injectable({ providedIn: 'root' })
export class TournamentsApiService {
  private readonly http = inject(HttpClient);

  getAll(query: TournamentQuery): Observable<TournamentResponse[]> {
    let params = new HttpParams();
    if (query.name) {
      params = params.set('name', query.name);
    }
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.dateFrom) {
      params = params.set('dateFrom', query.dateFrom);
    }
    if (query.dateTo) {
      params = params.set('dateTo', query.dateTo);
    }
    if (query.requiredSkillId) {
      params = params.set('requiredSkillId', query.requiredSkillId);
    }
    return this.http
      .get<TournamentResponse[]>(`${environment.apiUrl}/tournaments`, { params })
      .pipe(retryTransientRead());
  }

  getById(id: string): Observable<TournamentDetailResponse> {
    return this.http
      .get<TournamentDetailResponse>(`${environment.apiUrl}/tournaments/${id}`)
      .pipe(retryTransientRead());
  }

  changeStatus(id: string, request: ChangeTournamentStatusRequest): Observable<unknown> {
    return this.http.patch<unknown>(
      `${environment.apiUrl}/tournaments/${id}`,
      request,
      authRequired(),
    );
  }

  create(request: CreateTournamentRequest): Observable<TournamentResponse> {
    return this.http.post<TournamentResponse>(
      `${environment.apiUrl}/tournaments`,
      request,
      authRequired(),
    );
  }

  update(id: string, request: UpdateTournamentRequest): Observable<TournamentResponse> {
    return this.http.put<TournamentResponse>(
      `${environment.apiUrl}/tournaments/${id}`,
      request,
      authRequired(),
    );
  }
}
