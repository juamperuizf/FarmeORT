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
import { UserRole } from '../../../platform/auth/user-role';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { UserResponse } from '../../users/data-access/user.model';
import { UsersApiService } from '../../users/data-access/users-api.service';
import { TournamentResponse } from '../data-access/tournament.model';
import { TournamentsApiService } from '../data-access/tournaments-api.service';

interface FormView {
  loading: boolean;
  error: string | null;
  organizers: UserResponse[];
  lockedStatus: string | null;
}

const loadingView: FormView = { loading: true, error: null, organizers: [], lockedStatus: null };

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
    },
    { validators: endAfterStart },
  );

  protected readonly view$: Observable<FormView> = forkJoin({
    organizers: this.users.getAll({ role: UserRole.Organizer }),
    tournament: this.tournamentId ? this.tournaments.getById(this.tournamentId) : of(null),
  }).pipe(
    tap(({ tournament }) => {
      if (tournament) {
        this.fill(tournament);
      }
    }),
    map(({ organizers, tournament }) => ({
      loading: false,
      error: null,
      organizers,
      lockedStatus: tournament && tournament.status !== 'Open' ? tournament.status : null,
    })),
    catchError((error) =>
      of({ loading: false, error: apiErrorMessage(error), organizers: [], lockedStatus: null }),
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

  protected submit(): void {
    if (this.form.invalid || this.pending()) {
      this.form.markAllAsTouched();
      return;
    }

    const { code, name, description, startDate, endDate, capacity, organizerId } =
      this.form.getRawValue();
    const request$ = this.tournamentId
      ? this.tournaments.update(this.tournamentId, {
          name,
          description,
          startDate,
          endDate,
          capacity,
          organizerId,
        })
      : this.tournaments.create({
          code,
          name,
          description,
          startDate,
          endDate,
          capacity,
          organizerId,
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
    });
  }
}
