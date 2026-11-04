import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import { DeclareSkillRequest, PlayerSkillResponse } from '../models/repertoire.model';

@Injectable({ providedIn: 'root' })
export class RepertoireApiService {
  private readonly http = inject(HttpClient);

  getAll(): Observable<PlayerSkillResponse[]> {
    return this.http
      .get<PlayerSkillResponse[]>(`${environment.apiUrl}/me/skills`, authRequired())
      .pipe(retryTransientRead());
  }

  declare(request: DeclareSkillRequest): Observable<PlayerSkillResponse> {
    return this.http.post<PlayerSkillResponse>(
      `${environment.apiUrl}/me/skills`,
      request,
      authRequired(),
    );
  }

  remove(skillId: string): Observable<void> {
    return this.http.delete<void>(`${environment.apiUrl}/me/skills/${skillId}`, authRequired());
  }
}
