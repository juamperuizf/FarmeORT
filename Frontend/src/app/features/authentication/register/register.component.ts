import { AsyncPipe } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { BehaviorSubject, finalize } from 'rxjs';
import { AuthApiService } from '../../../platform/auth/auth-api.service';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { SubmissionState } from '../../../platform/http/submission-state';
import {
  latestBirthDate,
  minimumAge,
  passwordRequirements,
} from '../../../shared/forms/user-fields.validators';

@Component({
  selector: 'app-register',
  imports: [
    AsyncPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    RouterLink,
  ],
  templateUrl: './register.component.html',
  styleUrl: '../authentication.css',
})
export class RegisterComponent {
  private readonly api = inject(AuthApiService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);
  private readonly submission = new BehaviorSubject<SubmissionState>({
    pending: false,
    error: null,
  });

  protected readonly submission$ = this.submission.asObservable();
  protected readonly latestBirthDate = latestBirthDate();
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
  });

  protected submit(): void {
    if (this.form.invalid || this.submission.value.pending) {
      this.form.markAllAsTouched();
      return;
    }

    this.submission.next({ pending: true, error: null });
    this.api
      .register(this.form.getRawValue())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submission.next({ ...this.submission.value, pending: false })),
      )
      .subscribe({
        next: (player) => {
          this.form.controls.password.reset();
          void this.router.navigate(['/login'], {
            queryParams: { registered: true, email: player.email },
          });
        },
        error: (error: unknown) =>
          this.submission.next({ pending: false, error: apiErrorMessage(error) }),
      });
  }
}
