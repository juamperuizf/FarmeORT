import { AsyncPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  finalize,
  map,
  Observable,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { SessionStore } from '../../platform/auth/session.store';
import { userRoleLabels } from '../../platform/auth/user-role';
import { apiErrorMessage } from '../../platform/http/api-error';
import { CollectionState } from '../../platform/http/collection-state';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { UserQuery, UserResponse } from './data-access/user.model';
import { UsersApiService } from './data-access/users-api.service';

@Component({
  selector: 'app-users',
  imports: [
    AsyncPipe,
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    QueryStatusComponent,
    RouterLink,
  ],
  templateUrl: './users.component.html',
  styleUrl: './users.component.css',
})
export class UsersComponent {
  private readonly api = inject(UsersApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly query = new BehaviorSubject<UserQuery>({});

  protected name = '';
  protected lastName = '';
  protected nickname = '';
  protected readonly roleLabels = userRoleLabels;
  protected readonly currentUserId = inject(SessionStore).current?.userId;
  protected readonly confirmingUserId = signal<string | null>(null);
  protected readonly removingUserId = signal<string | null>(null);
  protected readonly removeError = signal<string | null>(null);

  protected readonly state$: Observable<CollectionState<UserResponse>> = this.query.pipe(
    switchMap((query) =>
      this.api.getAll(query).pipe(
        map((data) => ({ loading: false, data, error: null })),
        catchError((error) => of({ loading: false, data: [], error: apiErrorMessage(error) })),
        startWith({ loading: true, data: [], error: null }),
      ),
    ),
  );

  protected search(): void {
    this.query.next({
      name: this.name.trim() || undefined,
      lastName: this.lastName.trim() || undefined,
      nickname: this.nickname.trim() || undefined,
    });
  }

  protected clear(): void {
    this.name = '';
    this.lastName = '';
    this.nickname = '';
    this.query.next({});
  }

  protected retry(): void {
    this.query.next(this.query.value);
  }

  protected askRemoval(userId: string): void {
    this.removeError.set(null);
    this.confirmingUserId.set(userId);
  }

  protected cancelRemoval(): void {
    this.confirmingUserId.set(null);
  }

  protected confirmRemoval(userId: string): void {
    if (this.removingUserId()) {
      return;
    }

    this.removingUserId.set(userId);
    this.removeError.set(null);
    this.api
      .remove(userId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.removingUserId.set(null);
          this.confirmingUserId.set(null);
        }),
      )
      .subscribe({
        next: () => this.query.next(this.query.value),
        error: (error: unknown) => this.removeError.set(apiErrorMessage(error)),
      });
  }
}
