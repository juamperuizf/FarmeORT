import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { TournamentQuery, TournamentResponse } from './tournament.model';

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
}
