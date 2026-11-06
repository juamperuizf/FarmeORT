import { AsyncPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  Observable,
  Subject,
  catchError,
  combineLatest,
  map,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { CollectionState } from '../../../platform/http/collection-state';
import { QueryStatusComponent } from '../../../shared/ui/query-status/query-status.component';
import {
  BattleFilters,
  BattleParticipant,
  BattleResponse,
  BattleStatus,
  battleStatusLabels,
} from '../models/battle.model';
import { BattlesApiService } from '../services/battles-api.service';

interface FilterOptions {
  players: BattleParticipant[];
  rounds: number[];
}

interface TournamentBattlesView extends CollectionState<BattleResponse> {
  tournamentId: string;
  options: FilterOptions | null;
}

@Component({
  selector: 'app-tournament-battles',
  imports: [
    AsyncPipe,
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatSelectModule,
    QueryStatusComponent,
    RouterLink,
  ],
  templateUrl: './tournament-battles.component.html',
  styleUrl: './tournament-battles.component.css',
})
export class TournamentBattlesComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly battles = inject(BattlesApiService);
  private readonly reload = new BehaviorSubject<void>(undefined);
  private readonly filters = new Subject<BattleFilters>();

  protected readonly statusLabels = battleStatusLabels;
  protected readonly statuses = Object.keys(battleStatusLabels) as BattleStatus[];
  protected status: BattleStatus | '' = '';
  protected round: number | '' = '';
  protected playerId = '';

  protected readonly view$ = combineLatest([this.route.paramMap, this.reload]).pipe(
    switchMap(([params]) => {
      this.resetFields();
      return this.load(params.get('id') ?? '');
    }),
  );

  protected search(): void {
    this.filters.next({
      status: this.status || undefined,
      round: this.round || undefined,
      playerId: this.playerId || undefined,
    });
  }

  protected clear(): void {
    this.resetFields();
    this.filters.next({});
  }

  protected retry(options: FilterOptions | null): void {
    if (options) {
      this.search();
    } else {
      this.reload.next();
    }
  }

  private resetFields(): void {
    this.status = '';
    this.round = '';
    this.playerId = '';
  }

  private load(tournamentId: string): Observable<TournamentBattlesView> {
    const loading: TournamentBattlesView = {
      tournamentId,
      data: [],
      options: null,
      loading: true,
      error: null,
    };
    return this.battles.getByTournament(tournamentId, {}).pipe(
      switchMap((data) => {
        const participants = new Map<string, BattleParticipant>();
        for (const { playerA, playerB } of data) {
          participants.set(playerA.id, playerA);
          participants.set(playerB.id, playerB);
        }
        const options = {
          players: [...participants.values()].sort((a, b) => a.nickname.localeCompare(b.nickname)),
          rounds: [...new Set(data.map((battle) => battle.round))].sort((a, b) => a - b),
        };
        const pending = { ...loading, options };
        return this.filters.pipe(
          switchMap((filters) =>
            this.battles.getByTournament(tournamentId, filters).pipe(
              map((result) => ({ ...pending, data: result, loading: false })),
              catchError((error: unknown) =>
                of({ ...pending, loading: false, error: apiErrorMessage(error) }),
              ),
              startWith(pending),
            ),
          ),
          startWith({ ...pending, data, loading: false }),
        );
      }),
      catchError((error: unknown) =>
        of({ ...loading, loading: false, error: apiErrorMessage(error) }),
      ),
      startWith(loading),
    );
  }
}
