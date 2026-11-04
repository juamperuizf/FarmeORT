import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import {
  CreateSkillRequest,
  SkillQuery,
  SkillResponse,
  UpdateSkillRequest,
} from '../models/skill.model';

@Injectable({ providedIn: 'root' })
export class SkillsApiService {
  private readonly http = inject(HttpClient);

  getAll(query: SkillQuery): Observable<SkillResponse[]> {
    let params = new HttpParams();
    if (query.name) {
      params = params.set('name', query.name);
    }
    if (query.category) {
      params = params.set('category', query.category);
    }
    if (query.difficulty !== undefined) {
      params = params.set('difficulty', query.difficulty);
    }
    if (query.isActive !== undefined) {
      params = params.set('isActive', query.isActive);
    }
    return this.http
      .get<SkillResponse[]>(`${environment.apiUrl}/skills`, {
        params,
        ...authRequired(),
      })
      .pipe(retryTransientRead());
  }

  getById(id: string): Observable<SkillResponse> {
    return this.http
      .get<SkillResponse>(`${environment.apiUrl}/skills/${id}`, authRequired())
      .pipe(retryTransientRead());
  }

  create(request: CreateSkillRequest): Observable<SkillResponse> {
    return this.http.post<SkillResponse>(`${environment.apiUrl}/skills`, request, authRequired());
  }

  update(id: string, request: UpdateSkillRequest): Observable<SkillResponse> {
    return this.http.put<SkillResponse>(
      `${environment.apiUrl}/skills/${id}`,
      request,
      authRequired(),
    );
  }
}
