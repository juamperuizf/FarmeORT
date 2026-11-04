import { inject, Injectable } from '@angular/core';
import { finalize, Observable, of, tap } from 'rxjs';
import { AuthApiService } from './auth-api.service';
import { LoginRequest, LoginResponse } from '../models/auth.model';
import { SessionStore } from './session.store';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(AuthApiService);
  private readonly sessions = inject(SessionStore);

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.api.login(request).pipe(tap((response) => this.sessions.start(response)));
  }

  logout(): Observable<void> {
    const request = this.sessions.current ? this.api.logout() : of(undefined);
    return request.pipe(finalize(() => this.sessions.clear()));
  }
}
