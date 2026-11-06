import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import {
  BattleDetailResponse,
  LaunchSkillResponse,
  MyBattleResponse,
  ResolveBattleRequest,
  ResolveBattleResponse,
} from '../models/battle.model';

@Injectable({ providedIn: 'root' })
export class BattlesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/battles`;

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
