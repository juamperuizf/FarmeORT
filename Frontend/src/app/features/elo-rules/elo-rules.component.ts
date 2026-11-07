import { AsyncPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { BehaviorSubject, catchError, map, Observable, of, startWith, switchMap } from 'rxjs';
import { apiErrorMessage } from '../../platform/http/api-error';
import { CollectionState } from '../../platform/http/collection-state';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { EloRuleResponse } from './models/elo-rule.model';
import { EloRulesApiService } from './services/elo-rules-api.service';

@Component({
  selector: 'app-elo-rules',
  imports: [AsyncPipe, MatButtonModule, MatCardModule, QueryStatusComponent, RouterLink],
  templateUrl: './elo-rules.component.html',
  styleUrl: './elo-rules.component.css',
})
export class EloRulesComponent {
  private readonly api = inject(EloRulesApiService);
  private readonly refresh = new BehaviorSubject<void>(undefined);

  protected readonly state$: Observable<CollectionState<EloRuleResponse>> = this.refresh.pipe(
    switchMap(() =>
      this.api.getAll().pipe(
        map((data) => ({ loading: false, data, error: null })),
        catchError((error) => of({ loading: false, data: [], error: apiErrorMessage(error) })),
        startWith({ loading: true, data: [], error: null }),
      ),
    ),
  );

  protected retry(): void {
    this.refresh.next();
  }
}
