import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { authRequired } from '../../auth/auth-context';
import { RoundGenerationResponse } from '../models/tournament.model';

@Injectable({ providedIn: 'root' })
export class RoundsApiService {
  private readonly http = inject(HttpClient);

  generate(tournamentId: string): Observable<RoundGenerationResponse> {
    return this.http.post<RoundGenerationResponse>(
      `${environment.apiUrl}/tournaments/${tournamentId}/rounds`,
      {},
      authRequired(),
    );
  }
}
