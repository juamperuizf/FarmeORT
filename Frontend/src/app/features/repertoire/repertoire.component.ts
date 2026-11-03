import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import {
  BehaviorSubject,
  catchError,
  finalize,
  forkJoin,
  map,
  Observable,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { apiErrorMessage } from '../../platform/http/api-error';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { SkillResponse } from '../skills/data-access/skill.model';
import { SkillsApiService } from '../skills/data-access/skills-api.service';
import { RepertoireApiService } from './data-access/repertoire-api.service';
import { PlayerSkillResponse } from './data-access/repertoire.model';

interface RepertoireView {
  loading: boolean;
  error: string | null;
  declared: PlayerSkillResponse[];
  available: SkillResponse[];
}

@Component({
  selector: 'app-repertoire',
  imports: [
    AsyncPipe,
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatProgressBarModule,
    MatSelectModule,
    QueryStatusComponent,
  ],
  templateUrl: './repertoire.component.html',
  styleUrl: './repertoire.component.css',
})
export class RepertoireComponent {
  private readonly repertoire = inject(RepertoireApiService);
  private readonly skills = inject(SkillsApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);
  private readonly reload = new BehaviorSubject<void>(undefined);

  protected readonly levels = [1, 2, 3, 4, 5];
  protected readonly declaring = signal(false);
  protected readonly declareError = signal<string | null>(null);
  protected readonly confirmingSkillId = signal<string | null>(null);
  protected readonly removingSkillId = signal<string | null>(null);
  protected readonly removeError = signal<string | null>(null);
  protected readonly form = this.builder.group({
    skillId: ['', Validators.required],
    masteryLevel: [1, [Validators.required, Validators.min(1), Validators.max(5)]],
  });

  protected readonly view$: Observable<RepertoireView> = this.reload.pipe(
    switchMap(() =>
      forkJoin({
        declared: this.repertoire.getAll(),
        catalog: this.skills.getAll({ isActive: true }),
      }).pipe(
        map(({ declared, catalog }) => ({
          loading: false,
          error: null,
          declared,
          available: catalog.filter((skill) => !declared.some((d) => d.skillId === skill.id)),
        })),
        catchError((error) =>
          of({ loading: false, error: apiErrorMessage(error), declared: [], available: [] }),
        ),
        startWith({ loading: true, error: null, declared: [], available: [] }),
      ),
    ),
  );

  protected declare(): void {
    if (this.form.invalid || this.declaring()) {
      this.form.markAllAsTouched();
      return;
    }

    this.declaring.set(true);
    this.declareError.set(null);
    this.repertoire
      .declare(this.form.getRawValue())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.declaring.set(false)),
      )
      .subscribe({
        next: () => {
          this.form.reset({ skillId: '', masteryLevel: 1 });
          this.reload.next();
        },
        error: (error: unknown) => this.declareError.set(apiErrorMessage(error)),
      });
  }

  protected askRemoval(skillId: string): void {
    this.removeError.set(null);
    this.confirmingSkillId.set(skillId);
  }

  protected cancelRemoval(): void {
    this.confirmingSkillId.set(null);
  }

  protected confirmRemoval(skillId: string): void {
    if (this.removingSkillId()) {
      return;
    }

    this.removingSkillId.set(skillId);
    this.removeError.set(null);
    this.repertoire
      .remove(skillId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.removingSkillId.set(null);
          this.confirmingSkillId.set(null);
        }),
      )
      .subscribe({
        next: () => this.reload.next(),
        error: (error: unknown) => this.removeError.set(apiErrorMessage(error)),
      });
  }

  protected retry(): void {
    this.reload.next();
  }
}
