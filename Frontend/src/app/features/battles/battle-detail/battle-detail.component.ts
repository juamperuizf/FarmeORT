import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  Observable,
  catchError,
  combineLatest,
  finalize,
  forkJoin,
  map,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { QueryStatusComponent } from '../../../shared/ui/query-status/query-status.component';
import { UserRole } from '../../auth/models/user-role';
import { SessionStore } from '../../auth/services/session.store';
import { PlayerSkillResponse } from '../../repertoire/models/repertoire.model';
import { RepertoireApiService } from '../../repertoire/services/repertoire-api.service';
import { SkillResponse } from '../../skills/models/skill.model';
import { TournamentsApiService } from '../../tournaments/services/tournaments-api.service';
import { BattleDetailResponse, battleStatusLabels } from '../models/battle.model';
import { BattlesApiService } from '../services/battles-api.service';

interface BattleDetailView {
  battle: BattleDetailResponse;
  tournamentName: string;
  tournamentSuspended: boolean;
  canLaunch: boolean;
  canResolve: boolean;
  launchableSkills: PlayerSkillResponse[];
  requiredSkills: SkillResponse[];
}

type DetailState =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; view: BattleDetailView };

@Component({
  selector: 'app-battle-detail',
  imports: [
    AsyncPipe,
    DatePipe,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    QueryStatusComponent,
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './battle-detail.component.html',
  styleUrl: './battle-detail.component.css',
})
export class BattleDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly sessions = inject(SessionStore);
  private readonly battles = inject(BattlesApiService);
  private readonly tournaments = inject(TournamentsApiService);
  private readonly repertoire = inject(RepertoireApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);
  private readonly reload = new BehaviorSubject<void>(undefined);

  protected readonly statusLabels = battleStatusLabels;
  protected readonly pending = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly launchForm = this.builder.group({ skillId: ['', Validators.required] });
  protected readonly resolveForm = this.builder.group({
    winnerPlayerId: ['', Validators.required],
    comment: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(500)]],
  });
  protected readonly view$ = combineLatest([this.route.paramMap, this.reload]).pipe(
    switchMap(([params]) => this.load(params.get('id') ?? '')),
  );

  protected refresh(): void {
    this.reload.next();
  }

  protected launch(battleId: string): void {
    if (this.launchForm.invalid || this.pending()) {
      this.launchForm.markAllAsTouched();
      return;
    }

    this.submit(
      this.battles.launch(battleId, this.launchForm.controls.skillId.value),
      'Lanzamiento registrado.',
      () => this.launchForm.reset(),
    );
  }

  protected resolve(battleId: string): void {
    if (this.resolveForm.invalid || this.pending()) {
      this.resolveForm.markAllAsTouched();
      return;
    }

    this.submit(
      this.battles.resolve(battleId, this.resolveForm.getRawValue()),
      'Fallo registrado.',
      () => this.resolveForm.reset(),
    );
  }

  private load(id: string): Observable<DetailState> {
    const session = this.sessions.current;
    return this.battles.getById(id).pipe(
      switchMap((battle) => {
        const canLaunch =
          session?.role === UserRole.Player &&
          battle.status === 'Pending' &&
          battle.currentPlayerId === session.userId;
        return forkJoin({
          tournament: this.tournaments.getById(battle.tournamentId),
          repertoire: canLaunch ? this.repertoire.getAll() : of([]),
        }).pipe(
          map(({ tournament, repertoire }): DetailState => {
            const usedSkillIds = new Set(
              battle.launches
                .filter((launch) => launch.playerNickname === battle.currentPlayerNickname)
                .map((launch) => launch.skillId),
            );
            const requiredSkills = tournament.requiredSkills.filter(
              (skill) => !usedSkillIds.has(skill.id),
            );
            const tournamentSuspended = tournament.status === 'Suspended';
            const canResolve =
              session?.role === UserRole.Organizer &&
              tournament.organizerId === session.userId &&
              !tournamentSuspended &&
              (battle.status === 'Pending' || battle.status === 'Arbitration');
            return {
              kind: 'ready',
              view: {
                battle,
                tournamentName: tournament.name,
                tournamentSuspended,
                canLaunch: canLaunch && !tournamentSuspended,
                canResolve,
                launchableSkills: repertoire.filter((skill) => !usedSkillIds.has(skill.skillId)),
                requiredSkills,
              },
            };
          }),
        );
      }),
      catchError((error: unknown) =>
        of<DetailState>({ kind: 'error', message: apiErrorMessage(error) }),
      ),
      startWith<DetailState>({ kind: 'loading' }),
    );
  }

  private submit(request: Observable<unknown>, message: string, reset: () => void): void {
    this.pending.set(true);
    this.notice.set(null);
    this.actionError.set(null);
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.pending.set(false)),
      )
      .subscribe({
        next: () => {
          reset();
          this.notice.set(message);
          this.refresh();
        },
        error: (error: unknown) => this.actionError.set(apiErrorMessage(error)),
      });
  }
}
