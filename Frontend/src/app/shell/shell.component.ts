import { AsyncPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { BehaviorSubject, finalize } from 'rxjs';
import { AuthService } from '../features/auth/services/auth.service';
import { SessionStore } from '../features/auth/services/session.store';
import { UserRole, userRoleLabels } from '../features/auth/models/user-role';
import { SubmissionState } from '../platform/http/submission-state';

@Component({
  selector: 'app-shell',
  imports: [AsyncPipe, MatButtonModule, RouterLink, RouterLinkActive],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.css',
})
export class ShellComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly logoutState = new BehaviorSubject<SubmissionState>({
    pending: false,
    error: null,
  });

  protected readonly session$ = inject(SessionStore).session$;
  protected readonly logoutState$ = this.logoutState.asObservable();
  protected readonly roleLabels = userRoleLabels;
  protected readonly roles = UserRole;

  protected logout(): void {
    if (this.logoutState.value.pending) {
      return;
    }
    this.logoutState.next({ pending: true, error: null });
    this.auth
      .logout()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.logoutState.next({ ...this.logoutState.value, pending: false })),
      )
      .subscribe({
        next: () => void this.router.navigate(['/tournaments']),
        error: (error: unknown) => {
          const expired = error instanceof HttpErrorResponse && error.status === 401;
          this.logoutState.next({
            pending: false,
            error: expired
              ? null
              : 'Se cerró la sesión en este navegador. No pudimos confirmar la salida con el servidor.',
          });
          if (!expired) {
            void this.router.navigate(['/tournaments']);
          }
        },
      });
  }
}
