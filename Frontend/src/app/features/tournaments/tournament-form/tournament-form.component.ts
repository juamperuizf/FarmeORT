import { AsyncPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, forkJoin, map, Observable, of, startWith, tap } from 'rxjs';
import { UserRole } from '../../auth/models/user-role';
import { EloRuleResponse, standardEloRuleName } from '../../elo-rules/models/elo-rule.model';
import { EloRulesApiService } from '../../elo-rules/services/elo-rules-api.service';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { UserResponse } from '../../users/models/user.model';
import { UsersApiService } from '../../users/services/users-api.service';
import { TournamentResponse, tournamentStatusLabels } from '../models/tournament.model';
import { TournamentsApiService } from '../services/tournaments-api.service';

interface FormView {
  loading: boolean;
  error: string | null;
  organizers: UserResponse[];
  eloRules: EloRuleResponse[];
  lockedStatus: string | null;
}

const loadingView: FormView = {
  loading: true,
  error: null,
  organizers: [],
  eloRules: [],
  lockedStatus: null,
};

function todayIso(): string {
  const today = new Date();
  const month = String(today.getMonth() + 1).padStart(2, '0');
  const day = String(today.getDate()).padStart(2, '0');
  return `${today.getFullYear()}-${month}-${day}`;
}

function endAfterStart(group: AbstractControl): ValidationErrors | null {
  const start = group.get('startDate')?.value;
  const end = group.get('endDate')?.value;
  return start && end && end <= start ? { endBeforeStart: true } : null;
}

@Component({
  selector: 'app-tournament-form',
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
  templateUrl: './tournament-form.component.html',
  styleUrl: './tournament-form.component.css',
})
export class TournamentFormComponent {
  private readonly tournaments = inject(TournamentsApiService);
  private readonly users = inject(UsersApiService);
  private readonly eloRules = inject(EloRulesApiService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);

  protected readonly tournamentId = this.route.snapshot.paramMap.get('id');
  protected readonly capacities = [4, 8, 16, 32, 64];
  protected readonly today = todayIso();
  protected readonly pending = signal(false);
  protected readonly submitError = signal<string | null>(null);
  protected readonly form = this.builder.group(
    {
      code: [
        '',
        [
          Validators.required,
          Validators.minLength(5),
          Validators.maxLength(20),
          Validators.pattern(/^[\p{L}\p{Nd}]+$/u),
        ],
      ],
      name: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(60)]],
      description: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(500)]],
      startDate: ['', Validators.required],
      endDate: ['', Validators.required],
      capacity: [8, Validators.required],
      organizerId: ['', Validators.required],
      eloRuleId: ['', Validators.required],
    },
    { validators: endAfterStart },
  );

  protected readonly view$: Observable<FormView> = forkJoin({
    organizers: this.users.getAll({ role: UserRole.Organizer }),
    eloRules: this.eloRules.getAll(),
    tournament: this.tournamentId ? this.tournaments.getById(this.tournamentId) : of(null),
  }).pipe(
    tap(({ eloRules, tournament }) => {
      if (tournament) {
        this.fill(tournament);
      } else {
        this.preselectStandardRule(eloRules);
      }
    }),
    map(({ organizers, eloRules, tournament }) => ({
      loading: false,
      error: null,
      organizers,
      eloRules,
      lockedStatus:
        tournament && tournament.status !== 'Open'
          ? tournamentStatusLabels[tournament.status]
          : null,
    })),
    catchError((error) =>
      of({
        loading: false,
        error: apiErrorMessage(error),
        organizers: [],
        eloRules: [],
        lockedStatus: null,
      }),
    ),
    startWith(loadingView),
  );

  constructor() {
    if (this.tournamentId) {
      this.form.controls.code.disable();
    } else {
      this.form.controls.startDate.addValidators((control) =>
        control.value && control.value < this.today ? { startInPast: true } : null,
      );
    }
  }

  protected organizerLabel(user: UserResponse): string {
    return `${user.name} ${user.lastName} (${user.nickname})`;
  }

  protected eloRuleLabel(rule: EloRuleResponse): string {
    return `${rule.name} (K ${rule.kFactor})`;
  }

  protected submit(): void {
    if (this.form.invalid || this.pending()) {
      this.form.markAllAsTouched();
      return;
    }

    const { code, name, description, startDate, endDate, capacity, organizerId, eloRuleId } =
      this.form.getRawValue();
    const request$ = this.tournamentId
      ? this.tournaments.update(this.tournamentId, {
          name,
          description,
          startDate,
          endDate,
          capacity,
          organizerId,
          eloRuleId,
        })
      : this.tournaments.create({
          code,
          name,
          description,
          startDate,
          endDate,
          capacity,
          organizerId,
          eloRuleId,
        });

    this.pending.set(true);
    this.submitError.set(null);
    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => void this.router.navigate(['/tournaments']),
        error: (error: unknown) => this.submitError.set(apiErrorMessage(error)),
      });
  }

  private fill(tournament: TournamentResponse): void {
    this.form.patchValue({
      code: tournament.code,
      name: tournament.name,
      description: tournament.description,
      startDate: tournament.startDate.slice(0, 10),
      endDate: tournament.endDate.slice(0, 10),
      capacity: tournament.capacity,
      organizerId: tournament.organizerId,
      eloRuleId: tournament.eloRuleId,
    });
  }

  private preselectStandardRule(rules: EloRuleResponse[]): void {
    const standard = rules.find((rule) => rule.name === standardEloRuleName) ?? rules[0];
    if (standard) {
      this.form.patchValue({ eloRuleId: standard.id });
    }
  }
}
