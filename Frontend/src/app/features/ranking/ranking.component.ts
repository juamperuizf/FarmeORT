import { AsyncPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { BehaviorSubject, catchError, map, Observable, of, startWith, switchMap } from 'rxjs';
import { apiErrorMessage } from '../../platform/http/api-error';
import { CollectionState } from '../../platform/http/collection-state';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { RankingEntryResponse } from './data-access/ranking-entry.model';
import { RankingApiService } from './data-access/ranking-api.service';

@Component({
  selector: 'app-ranking',
  imports: [
    AsyncPipe,
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatTableModule,
    QueryStatusComponent,
  ],
  templateUrl: './ranking.component.html',
  styleUrl: './ranking.component.css',
})
export class RankingComponent {
  private readonly api = inject(RankingApiService);
  private readonly query = new BehaviorSubject(10);

  protected top = 10;
  protected readonly columns = ['position', 'nickname', 'elo', 'wins', 'losses'];
  protected readonly state$: Observable<CollectionState<RankingEntryResponse>> = this.query.pipe(
    switchMap((top) =>
      this.api.getAll(top).pipe(
        map((data) => ({ loading: false, data, error: null })),
        catchError((error) => of({ loading: false, data: [], error: apiErrorMessage(error) })),
        startWith({ loading: true, data: [], error: null }),
      ),
    ),
  );

  protected search(form: NgForm): void {
    if (form.valid) {
      this.query.next(this.top);
    }
  }

  protected retry(): void {
    this.query.next(this.query.value);
  }
}
