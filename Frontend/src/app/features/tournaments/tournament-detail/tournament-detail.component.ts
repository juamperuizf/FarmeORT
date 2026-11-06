import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  finalize,
  forkJoin,
  map,
  Observable,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { apiErrorMessage } from '../../../platform/http/api-error';
import { QueryStatusComponent } from '../../../shared/ui/query-status/query-status.component';
import { UserRole } from '../../auth/models/user-role';
import { SessionStore } from '../../auth/services/session.store';
import { EnrollmentResponse } from '../../enrollments/models/enrollment.model';
import { EnrollmentsApiService } from '../../enrollments/services/enrollments-api.service';
import { PlayerSkillResponse } from '../../repertoire/models/repertoire.model';
import { RepertoireApiService } from '../../repertoire/services/repertoire-api.service';
import { SkillResponse } from '../../skills/models/skill.model';
import { SkillsApiService } from '../../skills/services/skills-api.service';
import { TournamentDetailResponse, tournamentStatusLabels } from '../models/tournament.model';
import { RequiredSkillsApiService } from '../services/required-skills-api.service';
import { RoundsApiService } from '../services/rounds-api.service';
import { TournamentsApiService } from '../services/tournaments-api.service';
import { TournamentBracketComponent } from '../tournament-bracket/tournament-bracket.component';

type TournamentAction = 'round' | 'finish' | 'cancel';

const actionLabels: Record<TournamentAction, string> = {
  round: 'Generar ronda',
  finish: 'Finalizar torneo',
  cancel: 'Cancelar torneo',
};

const confirmMessages: Record<TournamentAction, string> = {
  round: '¿Generar la próxima ronda con los jugadores que siguen en el torneo?',
  finish:
    '¿Finalizar el torneo? Solo se puede si todas las batallas están resueltas y queda un único jugador.',
  cancel: '¿Cancelar el torneo? Se cancelan las inscripciones y las batallas sin resolver.',
};

const actionNotices: Record<TournamentAction, string> = {
  round: 'Se generó la ronda.',
  finish: 'El torneo quedó finalizado.',
  cancel: 'El torneo quedó cancelado.',
};

interface DetailView {
  loading: boolean;
  error: string | null;
  tournament: TournamentDetailResponse | null;
  role: UserRole | null;
  isOwnerOrganizer: boolean;
  actions: TournamentAction[];
  requiredSkills: SkillResponse[];
  missingSkills: SkillResponse[];
  missingSkillNames: string;
  enrolled: boolean;
  addable: SkillResponse[];
}

const emptyView: DetailView = {
  loading: false,
  error: null,
  tournament: null,
  role: null,
  isOwnerOrganizer: false,
  actions: [],
  requiredSkills: [],
  missingSkills: [],
  missingSkillNames: '',
  enrolled: false,
  addable: [],
};

@Component({
  selector: 'app-tournament-detail',
  imports: [
    AsyncPipe,
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatProgressBarModule,
    MatSelectModule,
    QueryStatusComponent,
    RouterLink,
    TournamentBracketComponent,
  ],
  templateUrl: './tournament-detail.component.html',
  styleUrl: './tournament-detail.component.css',
})
export class TournamentDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly sessions = inject(SessionStore);
  private readonly tournaments = inject(TournamentsApiService);
  private readonly requiredSkillsApi = inject(RequiredSkillsApiService);
  private readonly rounds = inject(RoundsApiService);
  private readonly enrollments = inject(EnrollmentsApiService);
  private readonly repertoire = inject(RepertoireApiService);
  private readonly skills = inject(SkillsApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);
  private readonly reload = new BehaviorSubject<void>(undefined);

  protected readonly roles = UserRole;
  protected readonly statusLabels = tournamentStatusLabels;
  protected readonly maximumRequiredSkills = 2;
  protected readonly actionLabels = actionLabels;
  protected readonly confirmMessages = confirmMessages;
  protected readonly pendingAction = signal<TournamentAction | null>(null);
  protected readonly acting = signal(false);
  protected readonly actionError = signal<string | null>(null);
  protected readonly actionNotice = signal<string | null>(null);
  protected readonly enrolling = signal(false);
  protected readonly enrollError = signal<string | null>(null);
  protected readonly enrollNotice = signal<string | null>(null);
  protected readonly adding = signal(false);
  protected readonly addError = signal<string | null>(null);
  protected readonly confirmingSkillId = signal<string | null>(null);
  protected readonly removingSkillId = signal<string | null>(null);
  protected readonly removeError = signal<string | null>(null);
  protected readonly form = this.builder.group({ skillId: ['', Validators.required] });

  protected readonly view$: Observable<DetailView> = combineLatest([
    this.route.paramMap,
    this.reload,
  ]).pipe(switchMap(([params]) => this.load(params.get('id') ?? '')));

  protected openBattle(battleId: string): void {
    void this.router.navigate(['/battles', battleId]);
  }

  protected askAction(action: TournamentAction): void {
    this.actionError.set(null);
    this.actionNotice.set(null);
    this.pendingAction.set(action);
  }

  protected abortAction(): void {
    this.pendingAction.set(null);
  }

  protected confirmAction(tournamentId: string): void {
    const action = this.pendingAction();
    if (!action || this.acting()) {
      return;
    }

    this.acting.set(true);
    this.actionError.set(null);
    this.runAction(action, tournamentId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.acting.set(false);
          this.pendingAction.set(null);
        }),
      )
      .subscribe({
        next: () => {
          this.actionNotice.set(actionNotices[action]);
          this.reload.next();
        },
        error: (error: unknown) => this.actionError.set(apiErrorMessage(error)),
      });
  }

  protected enroll(tournamentId: string): void {
    if (this.enrolling()) {
      return;
    }

    this.enrolling.set(true);
    this.enrollError.set(null);
    this.enrollNotice.set(null);
    this.enrollments
      .enroll(tournamentId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.enrolling.set(false)),
      )
      .subscribe({
        next: () => {
          this.enrollNotice.set('Te inscribiste correctamente.');
          this.reload.next();
        },
        error: (error: unknown) => this.enrollError.set(apiErrorMessage(error)),
      });
  }

  protected addRequiredSkill(tournamentId: string): void {
    if (this.form.invalid || this.adding()) {
      this.form.markAllAsTouched();
      return;
    }

    this.adding.set(true);
    this.addError.set(null);
    this.requiredSkillsApi
      .add(tournamentId, this.form.getRawValue())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.adding.set(false)),
      )
      .subscribe({
        next: () => {
          this.form.reset({ skillId: '' });
          this.reload.next();
        },
        error: (error: unknown) => this.addError.set(apiErrorMessage(error)),
      });
  }

  protected askRemoval(skillId: string): void {
    this.removeError.set(null);
    this.confirmingSkillId.set(skillId);
  }

  protected cancelRemoval(): void {
    this.confirmingSkillId.set(null);
  }

  protected confirmRemoval(tournamentId: string, skillId: string): void {
    if (this.removingSkillId()) {
      return;
    }

    this.removingSkillId.set(skillId);
    this.removeError.set(null);
    this.requiredSkillsApi
      .remove(tournamentId, skillId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.removingSkillId.set(null);
          this.confirmingSkillId.set(null);
        }),
      )
      .subscribe({
        next: () => this.reload.next(),
        error: (error: unknown) => this.removeError.set(apiErrorMessage(error)),
      });
  }

  protected retry(): void {
    this.reload.next();
  }

  private runAction(action: TournamentAction, tournamentId: string): Observable<unknown> {
    switch (action) {
      case 'round':
        return this.rounds.generate(tournamentId);
      case 'finish':
        return this.tournaments.changeStatus(tournamentId, 'Finished');
      case 'cancel':
        return this.tournaments.changeStatus(tournamentId, 'Cancelled');
    }
  }

  private availableActions(
    tournament: TournamentDetailResponse,
    role: UserRole | undefined,
    isOwnerOrganizer: boolean,
  ): TournamentAction[] {
    const running = tournament.status === 'Open' || tournament.status === 'InProgress';
    const actions: TournamentAction[] = [];
    if (isOwnerOrganizer && running) {
      actions.push('round');
    }
    if (isOwnerOrganizer && tournament.status === 'InProgress') {
      actions.push('finish');
    }
    if (role === UserRole.Administrator && running) {
      actions.push('cancel');
    }
    return actions;
  }

  private load(id: string): Observable<DetailView> {
    const session = this.sessions.current;
    const isPlayer = session?.role === UserRole.Player;

    return this.tournaments.getById(id).pipe(
      switchMap((tournament) => {
        const isOwnerOrganizer =
          session?.role === UserRole.Organizer && tournament.organizerId === session.userId;

        return forkJoin({
          requiredSkills: this.requiredSkillsApi.getAll(id),
          declared: isPlayer ? this.repertoire.getAll() : of<PlayerSkillResponse[]>([]),
          accepted: isPlayer
            ? this.enrollments.getAll({ tournamentId: id, status: 'Accepted' })
            : of<EnrollmentResponse[]>([]),
          catalog: isOwnerOrganizer
            ? this.skills.getAll({ isActive: true })
            : of<SkillResponse[]>([]),
        }).pipe(
          map(({ requiredSkills, declared, accepted, catalog }) => {
            const missingSkills = requiredSkills.filter(
              (required) => !declared.some((skill) => skill.skillId === required.id),
            );

            return {
              ...emptyView,
              tournament,
              role: session?.role ?? null,
              isOwnerOrganizer,
              actions: this.availableActions(tournament, session?.role, isOwnerOrganizer),
              requiredSkills,
              missingSkills,
              missingSkillNames: missingSkills.map((skill) => skill.name).join(', '),
              enrolled: accepted.length > 0,
              addable: catalog.filter(
                (skill) => !requiredSkills.some((required) => required.id === skill.id),
              ),
            };
          }),
        );
      }),
      catchError((error) => of({ ...emptyView, error: apiErrorMessage(error) })),
      startWith({ ...emptyView, loading: true }),
    );
  }
}
