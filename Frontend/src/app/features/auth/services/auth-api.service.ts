import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { AUTH_REQUIRED } from '../auth-context';
import {
  LoginRequest,
  LoginResponse,
  PlayerResponse,
  RegisterPlayerRequest,
} from '../models/auth.model';

@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly http = inject(HttpClient);

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/auth/login`, request);
  }

  register(request: RegisterPlayerRequest): Observable<PlayerResponse> {
    return this.http.post<PlayerResponse>(`${environment.apiUrl}/players`, request);
  }

  logout(): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/auth/logout`, null, {
      context: new HttpContext().set(AUTH_REQUIRED, true),
    });
  }
}
