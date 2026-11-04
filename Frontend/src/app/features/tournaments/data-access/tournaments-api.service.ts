import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { authRequired } from '../../../platform/auth/auth-context';
import {
  CreateTournamentRequest,
  TournamentQuery,
  TournamentResponse,
  UpdateTournamentRequest,
} from './tournament.model';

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
    return this.http.get<TournamentResponse[]>(`${environment.apiUrl}/tournaments`, { params });
  }

  getById(id: string): Observable<TournamentResponse> {
    return this.http.get<TournamentResponse>(`${environment.apiUrl}/tournaments/${id}`);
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
