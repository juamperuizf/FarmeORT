import { AsyncPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { BehaviorSubject, catchError, map, Observable, of, startWith, switchMap } from 'rxjs';
import { apiErrorMessage } from '../../platform/http/api-error';
import { CollectionState } from '../../platform/http/collection-state';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { TournamentResponse } from '../tournaments/models/tournament.model';
import { TournamentsApiService } from '../tournaments/services/tournaments-api.service';
import { RankingEntryResponse } from './models/ranking-entry.model';
import { RankingApiService } from './services/ranking-api.service';

interface RankingQuery {
  top: number;
  tournamentId?: string;
}

@Component({
  selector: 'app-ranking',
  imports: [
    AsyncPipe,
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatTableModule,
    QueryStatusComponent,
  ],
  templateUrl: './ranking.component.html',
  styleUrl: './ranking.component.css',
})
export class RankingComponent {
  private readonly api = inject(RankingApiService);
  private readonly tournamentsApi = inject(TournamentsApiService);
  private readonly query = new BehaviorSubject<RankingQuery>({ top: 10 });

  protected top = 10;
  protected tournamentId = '';
  protected readonly columns = ['position', 'nickname', 'elo', 'wins', 'losses'];
  protected readonly tournaments$: Observable<TournamentResponse[]> = this.tournamentsApi
    .getAll({})
    .pipe(catchError(() => of([])));
  protected readonly state$: Observable<CollectionState<RankingEntryResponse>> = this.query.pipe(
    switchMap(({ top, tournamentId }) =>
      this.api.getAll(top, tournamentId).pipe(
        map((data) => ({ loading: false, data, error: null })),
        catchError((error) => of({ loading: false, data: [], error: apiErrorMessage(error) })),
        startWith({ loading: true, data: [], error: null }),
      ),
    ),
  );

  protected get scopeTitle(): string {
    return this.query.value.tournamentId ? 'Clasificación del torneo' : 'Clasificación global';
  }

  protected search(form: NgForm): void {
    if (form.valid) {
      this.query.next({ top: this.top, tournamentId: this.tournamentId || undefined });
    }
  }

  protected retry(): void {
    this.query.next(this.query.value);
  }
}
