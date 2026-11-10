import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import { AuditEntryResponse, AuditQuery } from '../models/audit-entry.model';

@Injectable({ providedIn: 'root' })
export class AuditApiService {
  private readonly http = inject(HttpClient);

  getEntries(query: AuditQuery): Observable<AuditEntryResponse[]> {
    const params = new HttpParams()
      .set('entity', query.entity)
      .set('entityId', query.entityId)
      .set('from', query.from)
      .set('to', query.to);
    return this.http
      .get<AuditEntryResponse[]>(`${environment.apiUrl}/audit-logs`, { ...authRequired(), params })
      .pipe(retryTransientRead());
  }
}
