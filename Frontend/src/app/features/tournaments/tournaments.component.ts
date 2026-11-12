import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  map,
  Observable,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { RouterLink } from '@angular/router';
import { SessionStore } from '../auth/services/session.store';
import { UserRole } from '../auth/models/user-role';
import { apiErrorMessage } from '../../platform/http/api-error';
import { CollectionState } from '../../platform/http/collection-state';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { SkillResponse } from '../skills/models/skill.model';
import { SkillsApiService } from '../skills/services/skills-api.service';
import {
  TournamentQuery,
  TournamentResponse,
  TournamentStatus,
  tournamentStatusLabels,
} from './models/tournament.model';
import { TournamentsApiService } from './services/tournaments-api.service';

@Component({
  selector: 'app-tournaments',
  imports: [
    AsyncPipe,
    DatePipe,
    FormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    QueryStatusComponent,
    RouterLink,
  ],
  templateUrl: './tournaments.component.html',
  styleUrl: './tournaments.component.css',
})
export class TournamentsComponent {
  private readonly api = inject(TournamentsApiService);
  private readonly skillsApi = inject(SkillsApiService);
  private readonly sessions = inject(SessionStore);
  private readonly query = new BehaviorSubject<TournamentQuery>({});

  protected name = '';
  protected status: TournamentStatus | '' = '';
  protected dateFrom = '';
  protected dateTo = '';
  protected requiredSkillId = '';
  protected readonly filterError = signal<string | null>(null);
  protected readonly statusLabels = tournamentStatusLabels;

  // The skill catalog requires a session, so visitors do not get this filter.
  protected readonly canFilterBySkill$ = this.sessions.session$.pipe(map((session) => !!session));

  protected readonly skills$: Observable<SkillResponse[]> = this.sessions.session$.pipe(
    switchMap((session) =>
      session ? this.skillsApi.getAll({}).pipe(catchError(() => of([]))) : of([]),
    ),
  );

  protected readonly isAdministrator$ = this.sessions.session$.pipe(
    map((session) => session?.role === UserRole.Administrator),
  );

  protected readonly state$: Observable<CollectionState<TournamentResponse>> = combineLatest([
    this.query,
    this.sessions.session$,
  ]).pipe(
    switchMap(([query]) =>
      this.api.getAll(query).pipe(
        map((data) => ({ loading: false, data, error: null })),
        catchError((error) => of({ loading: false, data: [], error: apiErrorMessage(error) })),
        startWith({ loading: true, data: [], error: null }),
      ),
    ),
  );

  protected search(): void {
    if (this.dateFrom && this.dateTo && this.dateFrom > this.dateTo) {
      this.filterError.set('La fecha desde no puede ser posterior a la fecha hasta.');
      return;
    }

    this.filterError.set(null);
    this.query.next({
      name: this.name.trim() || undefined,
      status: this.status || undefined,
      dateFrom: this.dateFrom ? `${this.dateFrom}T00:00:00Z` : undefined,
      dateTo: this.dateTo ? `${this.dateTo}T23:59:59.999Z` : undefined,
      requiredSkillId: this.requiredSkillId || undefined,
    });
  }

  protected clear(): void {
    this.name = '';
    this.status = '';
    this.dateFrom = '';
    this.dateTo = '';
    this.requiredSkillId = '';
    this.filterError.set(null);
    this.query.next({});
  }

  protected retry(): void {
    this.query.next(this.query.value);
  }
}
