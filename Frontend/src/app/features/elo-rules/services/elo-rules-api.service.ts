import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import {
  CreateEloRuleRequest,
  EloRuleResponse,
  UpdateEloRuleRequest,
} from '../models/elo-rule.model';

@Injectable({ providedIn: 'root' })
export class EloRulesApiService {
  private readonly http = inject(HttpClient);

  getAll(): Observable<EloRuleResponse[]> {
    return this.http
      .get<EloRuleResponse[]>(`${environment.apiUrl}/elo-rules`, authRequired())
      .pipe(retryTransientRead());
  }

  getById(id: string): Observable<EloRuleResponse> {
    return this.http
      .get<EloRuleResponse>(`${environment.apiUrl}/elo-rules/${id}`, authRequired())
      .pipe(retryTransientRead());
  }

  create(request: CreateEloRuleRequest): Observable<EloRuleResponse> {
    return this.http.post<EloRuleResponse>(
      `${environment.apiUrl}/elo-rules`,
      request,
      authRequired(),
    );
  }

  update(id: string, request: UpdateEloRuleRequest): Observable<EloRuleResponse> {
    return this.http.put<EloRuleResponse>(
      `${environment.apiUrl}/elo-rules/${id}`,
      request,
      authRequired(),
    );
  }
}
