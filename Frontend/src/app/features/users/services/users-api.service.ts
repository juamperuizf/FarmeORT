import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { retryTransientRead } from '../../../platform/http/retry-transient-read';
import { authRequired } from '../../auth/auth-context';
import {
  CreateUserRequest,
  UpdateUserRequest,
  UserQuery,
  UserResponse,
} from '../models/user.model';

@Injectable({ providedIn: 'root' })
export class UsersApiService {
  private readonly http = inject(HttpClient);

  getAll(query: UserQuery): Observable<UserResponse[]> {
    let params = new HttpParams();
    if (query.name) {
      params = params.set('name', query.name);
    }
    if (query.lastName) {
      params = params.set('lastName', query.lastName);
    }
    if (query.nickname) {
      params = params.set('nickname', query.nickname);
    }
    if (query.role) {
      params = params.set('role', query.role);
    }
    return this.http
      .get<UserResponse[]>(`${environment.apiUrl}/users`, {
        params,
        ...authRequired(),
      })
      .pipe(retryTransientRead());
  }

  getById(id: string): Observable<UserResponse> {
    return this.http
      .get<UserResponse>(`${environment.apiUrl}/users/${id}`, authRequired())
      .pipe(retryTransientRead());
  }

  create(request: CreateUserRequest): Observable<UserResponse> {
    return this.http.post<UserResponse>(`${environment.apiUrl}/users`, request, authRequired());
  }

  update(id: string, request: UpdateUserRequest): Observable<UserResponse> {
    return this.http.put<UserResponse>(
      `${environment.apiUrl}/users/${id}`,
      request,
      authRequired(),
    );
  }

  remove(id: string): Observable<void> {
    return this.http.delete<void>(`${environment.apiUrl}/users/${id}`, authRequired());
  }
}
