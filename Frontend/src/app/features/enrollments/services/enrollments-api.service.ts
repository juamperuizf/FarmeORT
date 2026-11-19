import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import {
  ChangeEnrollmentStatusRequest,
  EnrollmentQuery,
  EnrollmentResponse,
} from '../models/enrollment.model';

@Injectable({ providedIn: 'root' })
export class EnrollmentsApiService {
  private readonly http = inject(HttpClient);

  getAll(query: EnrollmentQuery): Observable<EnrollmentResponse[]> {
    let params = new HttpParams();
    if (query.tournamentId) {
      params = params.set('tournamentId', query.tournamentId);
    }
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.dateFrom) {
      params = params.set('dateFrom', query.dateFrom);
    }
    if (query.dateTo) {
      params = params.set('dateTo', query.dateTo);
    }
    return this.http
      .get<EnrollmentResponse[]>(`${environment.apiUrl}/enrollments`, {
        params,
        ...authRequired(),
      })
      .pipe(retryTransientRead());
  }

  enroll(tournamentId: string): Observable<EnrollmentResponse> {
    return this.http.post<EnrollmentResponse>(
      `${environment.apiUrl}/tournaments/${tournamentId}/enrollments`,
      {},
      authRequired(),
    );
  }

  cancel(id: string): Observable<EnrollmentResponse> {
    const request: ChangeEnrollmentStatusRequest = { status: 'Cancelled' };
    return this.http.patch<EnrollmentResponse>(
      `${environment.apiUrl}/enrollments/${id}`,
      request,
      authRequired(),
    );
  }
}
