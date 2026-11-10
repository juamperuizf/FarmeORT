import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import {
  ImporterResponse,
  ImportSkillsRequest,
  ImportSkillsResponse,
} from '../models/skill-import.model';

@Injectable({ providedIn: 'root' })
export class SkillImportersApiService {
  private readonly http = inject(HttpClient);

  getAll(): Observable<ImporterResponse[]> {
    return this.http
      .get<ImporterResponse[]>(`${environment.apiUrl}/skill-importers`, authRequired())
      .pipe(retryTransientRead());
  }

  import(name: string, request: ImportSkillsRequest): Observable<ImportSkillsResponse> {
    return this.http.post<ImportSkillsResponse>(
      `${environment.apiUrl}/skill-importers/${encodeURIComponent(name)}/imports`,
      request,
      authRequired(),
    );
  }
}
