import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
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
import { SessionStore } from '../../platform/auth/session.store';
import { UserRole } from '../../platform/auth/user-role';
import { apiErrorMessage } from '../../platform/http/api-error';
import { CollectionState } from '../../platform/http/collection-state';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import {
  TournamentQuery,
  TournamentResponse,
  TournamentStatus,
} from './data-access/tournament.model';
import { TournamentsApiService } from './data-access/tournaments-api.service';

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
  private readonly sessions = inject(SessionStore);
  private readonly query = new BehaviorSubject<TournamentQuery>({});

  protected name = '';
  protected status: TournamentStatus | '' = '';
  protected readonly statusLabels: Record<TournamentStatus, string> = {
    Open: 'Abierto',
    InProgress: 'En curso',
    Finished: 'Finalizado',
    Cancelled: 'Cancelado',
  };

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
    this.query.next({ name: this.name.trim() || undefined, status: this.status || undefined });
  }

  protected clear(): void {
    this.name = '';
    this.status = '';
    this.query.next({});
  }

  protected retry(): void {
    this.query.next(this.query.value);
  }
}
