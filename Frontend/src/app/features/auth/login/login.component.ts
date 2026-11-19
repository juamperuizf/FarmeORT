import { AsyncPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BehaviorSubject, finalize } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { UserRole } from '../models/user-role';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { SubmissionState } from '../../../platform/http/submission-state';

@Component({
  selector: 'app-login',
  imports: [
    AsyncPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    RouterLink,
  ],
  templateUrl: './login.component.html',
  styleUrl: '../authentication.css',
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);
  private readonly submission = new BehaviorSubject<SubmissionState>({
    pending: false,
    error: null,
  });

  protected readonly submission$ = this.submission.asObservable();
  protected readonly registered = this.route.snapshot.queryParamMap.get('registered') === 'true';
  protected readonly expired = this.route.snapshot.queryParamMap.get('expired') === 'true';
  protected readonly form = this.builder.group({
    email: [
      this.route.snapshot.queryParamMap.get('email') ?? '',
      [Validators.required, Validators.email],
    ],
    password: ['', Validators.required],
  });

  protected submit(): void {
    if (this.form.invalid || this.submission.value.pending) {
      this.form.markAllAsTouched();
      return;
    }

    this.submission.next({ pending: true, error: null });
    this.auth
      .login(this.form.getRawValue())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submission.next({ ...this.submission.value, pending: false })),
      )
      .subscribe({
        next: ({ role }) => {
          this.form.controls.password.reset();
          const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
          const defaultDestination = role === UserRole.Player ? '/battle-turns' : '/tournaments';
          const destination =
            returnUrl?.startsWith('/') && !returnUrl.startsWith('//') && !returnUrl.includes('\\')
              ? returnUrl
              : defaultDestination;
          void this.router.navigateByUrl(destination);
        },
        error: (error: unknown) => {
          this.form.controls.password.reset();
          this.submission.next({
            pending: false,
            error:
              error instanceof HttpErrorResponse && error.status === 401
                ? 'El correo o la contraseña son incorrectos.'
                : apiErrorMessage(error),
          });
        },
      });
  }
}
