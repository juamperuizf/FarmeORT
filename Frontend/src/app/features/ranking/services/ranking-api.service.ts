import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { RankingEntryResponse } from '../models/ranking-entry.model';

@Injectable({ providedIn: 'root' })
export class RankingApiService {
  private readonly http = inject(HttpClient);

  getAll(top: number, tournamentId?: string): Observable<RankingEntryResponse[]> {
    let params = new HttpParams().set('top', top);
    if (tournamentId) {
      params = params.set('tournamentId', tournamentId);
    }
    return this.http
      .get<RankingEntryResponse[]>(`${environment.apiUrl}/ranking`, { params })
      .pipe(retryTransientRead());
  }
}
