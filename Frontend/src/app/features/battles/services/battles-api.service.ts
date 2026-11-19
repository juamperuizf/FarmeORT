import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import {
  BattleDetailResponse,
  BattleFilters,
  BattleResponse,
  LaunchSkillResponse,
  MyBattleResponse,
  ResolveBattleRequest,
  ResolveBattleResponse,
} from '../models/battle.model';

@Injectable({ providedIn: 'root' })
export class BattlesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/battles`;

  getByTournament(tournamentId: string, filters: BattleFilters): Observable<BattleResponse[]> {
    let params = new HttpParams().set('tournamentId', tournamentId);
    if (filters.status) {
      params = params.set('status', filters.status);
    }
    if (filters.round !== undefined) {
      params = params.set('round', filters.round);
    }
    if (filters.playerId) {
      params = params.set('playerId', filters.playerId);
    }
    return this.http
      .get<BattleResponse[]>(this.url, { params, ...authRequired() })
      .pipe(retryTransientRead());
  }

  getMyTurns(): Observable<MyBattleResponse[]> {
    return this.http
      .get<MyBattleResponse[]>(`${environment.apiUrl}/me/battles`, {
        params: { myTurn: true },
        ...authRequired(),
      })
      .pipe(retryTransientRead());
  }

  getById(id: string): Observable<BattleDetailResponse> {
    return this.http
      .get<BattleDetailResponse>(`${this.url}/${id}`, authRequired())
      .pipe(retryTransientRead());
  }

  launch(id: string, skillId: string): Observable<LaunchSkillResponse> {
    return this.http.post<LaunchSkillResponse>(
      `${this.url}/${id}/launches`,
      { skillId },
      authRequired(),
    );
  }

  resolve(id: string, request: ResolveBattleRequest): Observable<ResolveBattleResponse> {
    return this.http.patch<ResolveBattleResponse>(`${this.url}/${id}`, request, authRequired());
  }
}
