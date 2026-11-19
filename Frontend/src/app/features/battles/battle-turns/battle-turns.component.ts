import { AsyncPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { BehaviorSubject, catchError, map, of, startWith, switchMap } from 'rxjs';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { CollectionState } from '../../../platform/http/collection-state';
import { QueryStatusComponent } from '../../../shared/ui/query-status/query-status.component';
import { MyBattleResponse } from '../models/battle.model';
import { BattlesApiService } from '../services/battles-api.service';

@Component({
  selector: 'app-battle-turns',
  imports: [AsyncPipe, MatButtonModule, QueryStatusComponent, RouterLink],
  templateUrl: './battle-turns.component.html',
  styleUrl: './battle-turns.component.css',
})
export class BattleTurnsComponent {
  private readonly battles = inject(BattlesApiService);
  private readonly reload = new BehaviorSubject<void>(undefined);

  protected readonly state$ = this.reload.pipe(
    switchMap(() =>
      this.battles.getMyTurns().pipe(
        map((data): CollectionState<MyBattleResponse> => ({ data, loading: false, error: null })),
        catchError((error: unknown) =>
          of({ data: [], loading: false, error: apiErrorMessage(error) }),
        ),
        startWith({ data: [], loading: true, error: null }),
      ),
    ),
  );

  protected refresh(): void {
    this.reload.next();
  }
}
