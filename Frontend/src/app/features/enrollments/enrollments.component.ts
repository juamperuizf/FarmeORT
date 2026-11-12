import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  finalize,
  map,
  Observable,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { apiErrorMessage } from '../../platform/http/api-error';
import { CollectionState } from '../../platform/http/collection-state';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { UserRole } from '../auth/models/user-role';
import { SessionStore } from '../auth/services/session.store';
import {
  EnrollmentQuery,
  EnrollmentResponse,
  EnrollmentStatus,
  enrollmentStatusLabels,
} from './models/enrollment.model';
import { EnrollmentsApiService } from './services/enrollments-api.service';

type EnrollmentFilters = Pick<EnrollmentQuery, 'status' | 'dateFrom' | 'dateTo'>;

/** Start of a local calendar day (yyyy-mm-dd) as a UTC instant, so the filter follows the user's dates. */
function startOfLocalDay(date: string): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(year, month - 1, day, 0, 0, 0, 0).toISOString();
}

/** Last millisecond of a local calendar day (yyyy-mm-dd) as a UTC instant. */
function endOfLocalDay(date: string): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(year, month - 1, day, 23, 59, 59, 999).toISOString();
}

interface EnrollmentsView extends CollectionState<EnrollmentResponse> {
  tournamentId: string | null;
}

const headings: Record<UserRole, { eyebrow: string; title: string; description: string }> = {
  [UserRole.Player]: {
    eyebrow: 'TUS TORNEOS',
    title: 'Mis inscripciones',
    description:
      'Consultá tus inscripciones y cancelá las que ya no quieras mantener. Solo se pueden cancelar mientras el torneo está abierto.',
  },
  [UserRole.Organizer]: {
    eyebrow: 'TUS TORNEOS',
    title: 'Inscripciones de mis torneos',
    description: 'Consultá quiénes se inscribieron en los torneos que organizás.',
  },
  [UserRole.Administrator]: {
    eyebrow: 'ADMINISTRACIÓN',
    title: 'Inscripciones',
    description: 'Consultá las inscripciones de todos los torneos.',
  },
};

@Component({
  selector: 'app-enrollments',
  imports: [
    AsyncPipe,
    DatePipe,
    FormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    QueryStatusComponent,
    RouterLink,
  ],
  templateUrl: './enrollments.component.html',
  styleUrl: './enrollments.component.css',
})
export class EnrollmentsComponent {
  private readonly api = inject(EnrollmentsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly filters = new BehaviorSubject<EnrollmentFilters>({});

  protected readonly role = inject(SessionStore).current?.role ?? UserRole.Player;
  protected readonly heading = headings[this.role];
  protected readonly isPlayer = this.role === UserRole.Player;
  protected readonly statusLabels = enrollmentStatusLabels;
  protected readonly cancellingId = signal<string | null>(null);
  protected readonly confirmingId = signal<string | null>(null);
  protected readonly cancelError = signal<string | null>(null);
  protected readonly filterError = signal<string | null>(null);

  protected status: EnrollmentStatus | '' = '';
  protected dateFrom = '';
  protected dateTo = '';

  protected readonly view$: Observable<EnrollmentsView> = combineLatest([
    this.route.queryParamMap.pipe(map((params) => params.get('tournamentId'))),
    this.filters,
  ]).pipe(
    switchMap(([tournamentId, filters]) =>
      this.api.getAll({ tournamentId: tournamentId ?? undefined, ...filters }).pipe(
        map((data) => ({ loading: false, data, error: null, tournamentId })),
        catchError((error) =>
          of({ loading: false, data: [], error: apiErrorMessage(error), tournamentId }),
        ),
        startWith({ loading: true, data: [], error: null, tournamentId }),
      ),
    ),
  );

  protected search(): void {
    if (this.dateFrom && this.dateTo && this.dateFrom > this.dateTo) {
      this.filterError.set('La fecha desde no puede ser posterior a la fecha hasta.');
      return;
    }

    this.filterError.set(null);
    this.filters.next({
      status: this.status || undefined,
      dateFrom: this.dateFrom ? startOfLocalDay(this.dateFrom) : undefined,
      dateTo: this.dateTo ? endOfLocalDay(this.dateTo) : undefined,
    });
  }

  protected clear(): void {
    this.status = '';
    this.dateFrom = '';
    this.dateTo = '';
    this.filterError.set(null);
    this.filters.next({});
  }

  protected askCancellation(id: string): void {
    this.cancelError.set(null);
    this.confirmingId.set(id);
  }

  protected abortCancellation(): void {
    this.confirmingId.set(null);
  }

  protected confirmCancellation(id: string): void {
    if (this.cancellingId()) {
      return;
    }

    this.cancellingId.set(id);
    this.cancelError.set(null);
    this.api
      .cancel(id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.cancellingId.set(null);
          this.confirmingId.set(null);
        }),
      )
      .subscribe({
        next: () => this.retry(),
        error: (error: unknown) => this.cancelError.set(apiErrorMessage(error)),
      });
  }

  protected retry(): void {
    this.filters.next(this.filters.value);
  }
}
