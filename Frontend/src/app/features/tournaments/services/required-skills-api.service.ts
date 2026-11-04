import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import { SkillResponse } from '../../skills/models/skill.model';
import { AddRequiredSkillRequest } from '../models/tournament.model';

@Injectable({ providedIn: 'root' })
export class RequiredSkillsApiService {
  private readonly http = inject(HttpClient);

  getAll(tournamentId: string): Observable<SkillResponse[]> {
    return this.http
      .get<SkillResponse[]>(`${environment.apiUrl}/tournaments/${tournamentId}/required-skills`)
      .pipe(retryTransientRead());
  }

  add(tournamentId: string, request: AddRequiredSkillRequest): Observable<SkillResponse[]> {
    return this.http.post<SkillResponse[]>(
      `${environment.apiUrl}/tournaments/${tournamentId}/required-skills`,
      request,
      authRequired(),
    );
  }

  remove(tournamentId: string, skillId: string): Observable<void> {
    return this.http.delete<void>(
      `${environment.apiUrl}/tournaments/${tournamentId}/required-skills/${skillId}`,
      authRequired(),
    );
  }
}
