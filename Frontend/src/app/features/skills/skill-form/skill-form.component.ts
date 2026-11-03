import { AsyncPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, map, Observable, of, startWith, tap } from 'rxjs';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { SkillsApiService } from '../data-access/skills-api.service';

interface LoadState {
  loading: boolean;
  error: string | null;
}

@Component({
  selector: 'app-skill-form',
  imports: [
    AsyncPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    RouterLink,
  ],
  templateUrl: './skill-form.component.html',
  styleUrl: './skill-form.component.css',
})
export class SkillFormComponent {
  private readonly api = inject(SkillsApiService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);

  protected readonly skillId = this.route.snapshot.paramMap.get('id');
  protected readonly difficulties = [1, 2, 3, 4, 5];
  protected readonly pending = signal(false);
  protected readonly submitError = signal<string | null>(null);
  protected readonly form = this.builder.group({
    code: [
      '',
      [
        Validators.required,
        Validators.minLength(5),
        Validators.maxLength(20),
        Validators.pattern(/^[\p{L}\p{Nd}]+$/u),
      ],
    ],
    name: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(40)]],
    description: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(300)]],
    category: ['', [Validators.required, Validators.pattern(/\S/)]],
    difficulty: [1, [Validators.required, Validators.min(1), Validators.max(5)]],
    isActive: [true],
  });

  protected readonly load$: Observable<LoadState> = this.skillId
    ? this.api.getById(this.skillId).pipe(
        tap((skill) => this.form.patchValue(skill)),
        map(() => ({ loading: false, error: null })),
        catchError((error) => of({ loading: false, error: apiErrorMessage(error) })),
        startWith({ loading: true, error: null }),
      )
    : of({ loading: false, error: null });

  constructor() {
    if (this.skillId) {
      this.form.controls.code.disable();
    }
  }

  protected submit(): void {
    if (this.form.invalid || this.pending()) {
      this.form.markAllAsTouched();
      return;
    }

    const { code, name, description, category, difficulty, isActive } = this.form.getRawValue();
    const request$ = this.skillId
      ? this.api.update(this.skillId, { name, description, category, difficulty, isActive })
      : this.api.create({ code, name, description, category, difficulty });

    this.pending.set(true);
    this.submitError.set(null);
    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => void this.router.navigate(['/skills']),
        error: (error: unknown) => this.submitError.set(apiErrorMessage(error)),
      });
  }
}
