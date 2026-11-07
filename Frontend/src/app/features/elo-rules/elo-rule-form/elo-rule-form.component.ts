import { AsyncPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, map, Observable, of, startWith, tap } from 'rxjs';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { EloRulesApiService } from '../services/elo-rules-api.service';

interface LoadState {
  loading: boolean;
  error: string | null;
}

@Component({
  selector: 'app-elo-rule-form',
  imports: [
    AsyncPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    RouterLink,
  ],
  templateUrl: './elo-rule-form.component.html',
  styleUrl: './elo-rule-form.component.css',
})
export class EloRuleFormComponent {
  private readonly api = inject(EloRulesApiService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);

  protected readonly ruleId = this.route.snapshot.paramMap.get('id');
  protected readonly pending = signal(false);
  protected readonly submitError = signal<string | null>(null);
  protected readonly form = this.builder.group({
    name: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(30)]],
    kFactor: [
      32,
      [Validators.required, Validators.min(0), Validators.max(64), Validators.pattern(/^\d+$/)],
    ],
  });

  protected readonly load$: Observable<LoadState> = this.ruleId
    ? this.api.getById(this.ruleId).pipe(
        tap((rule) => this.form.patchValue(rule)),
        map(() => ({ loading: false, error: null })),
        catchError((error) => of({ loading: false, error: apiErrorMessage(error) })),
        startWith({ loading: true, error: null }),
      )
    : of({ loading: false, error: null });

  protected submit(): void {
    if (this.form.invalid || this.pending()) {
      this.form.markAllAsTouched();
      return;
    }

    const { name, kFactor } = this.form.getRawValue();
    const request = { name: name.trim(), kFactor: Number(kFactor) };
    const request$ = this.ruleId ? this.api.update(this.ruleId, request) : this.api.create(request);

    this.pending.set(true);
    this.submitError.set(null);
    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => void this.router.navigate(['/elo-rules']),
        error: (error: unknown) => this.submitError.set(apiErrorMessage(error)),
      });
  }
}
