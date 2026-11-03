import { AsyncPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, map, Observable, of, startWith, tap } from 'rxjs';
import { SessionStore } from '../../../platform/auth/session.store';
import { UserRole, userRoleLabels } from '../../../platform/auth/user-role';
import { apiErrorMessage } from '../../../platform/http/api-error';
import {
  latestBirthDate,
  minimumAge,
  passwordRequirements,
} from '../../../shared/forms/user-fields.validators';
import { UsersApiService } from '../data-access/users-api.service';

interface LoadState {
  loading: boolean;
  error: string | null;
}

@Component({
  selector: 'app-user-form',
  imports: [
    AsyncPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    RouterLink,
  ],
  templateUrl: './user-form.component.html',
  styleUrl: './user-form.component.css',
})
export class UserFormComponent {
  private readonly api = inject(UsersApiService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);

  protected readonly userId = this.route.snapshot.paramMap.get('id');
  protected readonly isOwnUser = this.userId === inject(SessionStore).current?.userId;
  protected readonly roles = Object.values(UserRole);
  protected readonly roleLabels = userRoleLabels;
  protected readonly latestBirthDate = latestBirthDate();
  protected readonly pending = signal(false);
  protected readonly submitError = signal<string | null>(null);
  protected readonly form = this.builder.group({
    name: ['', [Validators.required, Validators.pattern(/\S/)]],
    lastName: [
      '',
      [
        Validators.required,
        Validators.minLength(3),
        Validators.maxLength(25),
        Validators.pattern(/\S/),
      ],
    ],
    email: ['', [Validators.required, Validators.email]],
    nickname: [
      '',
      [
        Validators.required,
        Validators.minLength(3),
        Validators.maxLength(20),
        Validators.pattern(/^[\p{L}\p{Nd}]+$/u),
      ],
    ],
    password: ['', [Validators.required, passwordRequirements]],
    birthDate: ['', [Validators.required, minimumAge]],
    role: [UserRole.Player, Validators.required],
  });

  protected readonly load$: Observable<LoadState> =
    this.userId && !this.isOwnUser
      ? this.api.getById(this.userId).pipe(
          tap((user) => this.form.patchValue(user)),
          map(() => ({ loading: false, error: null })),
          catchError((error) => of({ loading: false, error: apiErrorMessage(error) })),
          startWith({ loading: true, error: null }),
        )
      : of({ loading: false, error: null });

  constructor() {
    if (this.userId) {
      this.form.controls.password.disable();
    }
  }

  protected submit(): void {
    if (this.form.invalid || this.pending()) {
      this.form.markAllAsTouched();
      return;
    }

    const { name, lastName, email, nickname, password, birthDate, role } = this.form.getRawValue();
    const request$ = this.userId
      ? this.api.update(this.userId, { name, lastName, email, nickname, birthDate, role })
      : this.api.create({ name, lastName, email, nickname, password, birthDate, role });

    this.pending.set(true);
    this.submitError.set(null);
    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => void this.router.navigate(['/users']),
        error: (error: unknown) => this.submitError.set(apiErrorMessage(error)),
      });
  }
}
