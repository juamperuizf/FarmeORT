import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './features/auth/auth.guard';
import { UserRole } from './features/auth/models/user-role';

export const routes: Routes = [
  { path: '', redirectTo: 'tournaments', pathMatch: 'full' },
  {
    path: 'tournaments',
    title: 'Torneos | FarmeORT',
    loadComponent: () =>
      import('./features/tournaments/tournaments.component').then(
        (module) => module.TournamentsComponent,
      ),
  },
  {
    path: 'tournaments/new',
    title: 'Nuevo torneo | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/tournaments/tournament-form/tournament-form.component').then(
        (module) => module.TournamentFormComponent,
      ),
  },
  {
    path: 'tournaments/:id/edit',
    title: 'Editar torneo | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/tournaments/tournament-form/tournament-form.component').then(
        (module) => module.TournamentFormComponent,
      ),
  },
  {
    path: 'tournaments/:id/battles',
    title: 'Batallas del torneo | FarmeORT',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/battles/tournament-battles/tournament-battles.component').then(
        (module) => module.TournamentBattlesComponent,
      ),
  },
  {
    path: 'tournaments/:id',
    title: 'Detalle del torneo | FarmeORT',
    loadComponent: () =>
      import('./features/tournaments/tournament-detail/tournament-detail.component').then(
        (module) => module.TournamentDetailComponent,
      ),
  },
  {
    path: 'battle-turns',
    title: 'Mis turnos | FarmeORT',
    canActivate: [roleGuard(UserRole.Player)],
    loadComponent: () =>
      import('./features/battles/battle-turns/battle-turns.component').then(
        (module) => module.BattleTurnsComponent,
      ),
  },
  {
    path: 'battles/:id',
    title: 'Batalla | FarmeORT',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/battles/battle-detail/battle-detail.component').then(
        (module) => module.BattleDetailComponent,
      ),
  },
  {
    path: 'ranking',
    title: 'Ranking | FarmeORT',
    loadComponent: () =>
      import('./features/ranking/ranking.component').then((module) => module.RankingComponent),
  },
  {
    path: 'login',
    title: 'Ingresar | FarmeORT',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./features/auth/login/login.component').then((module) => module.LoginComponent),
  },
  {
    path: 'register',
    title: 'Crear cuenta | FarmeORT',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./features/auth/register/register.component').then(
        (module) => module.RegisterComponent,
      ),
  },
  {
    path: 'skills',
    title: 'Skills | FarmeORT',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/skills/skills.component').then((module) => module.SkillsComponent),
  },
  {
    path: 'skill-imports',
    title: 'Importar skills | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/skill-imports/skill-imports.component').then(
        (module) => module.SkillImportsComponent,
      ),
  },
  {
    path: 'skills/new',
    title: 'Nueva skill | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/skills/skill-form/skill-form.component').then(
        (module) => module.SkillFormComponent,
      ),
  },
  {
    path: 'skills/:id/edit',
    title: 'Editar skill | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/skills/skill-form/skill-form.component').then(
        (module) => module.SkillFormComponent,
      ),
  },
  {
    path: 'elo-rules',
    title: 'Reglas de ELO | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/elo-rules/elo-rules.component').then((module) => module.EloRulesComponent),
  },
  {
    path: 'audit',
    title: 'Auditoría | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/audit/audit.component').then((module) => module.AuditComponent),
  },
  {
    path: 'elo-rules/new',
    title: 'Nueva regla de ELO | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/elo-rules/elo-rule-form/elo-rule-form.component').then(
        (module) => module.EloRuleFormComponent,
      ),
  },
  {
    path: 'elo-rules/:id/edit',
    title: 'Editar regla de ELO | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/elo-rules/elo-rule-form/elo-rule-form.component').then(
        (module) => module.EloRuleFormComponent,
      ),
  },
  {
    path: 'repertoire',
    title: 'Mis skills | FarmeORT',
    canActivate: [roleGuard(UserRole.Player)],
    loadComponent: () =>
      import('./features/repertoire/repertoire.component').then(
        (module) => module.RepertoireComponent,
      ),
  },
  {
    path: 'enrollments',
    title: 'Inscripciones | FarmeORT',
    canActivate: [roleGuard(UserRole.Player, UserRole.Organizer, UserRole.Administrator)],
    loadComponent: () =>
      import('./features/enrollments/enrollments.component').then(
        (module) => module.EnrollmentsComponent,
      ),
  },
  {
    path: 'users',
    title: 'Usuarios | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/users/users.component').then((module) => module.UsersComponent),
  },
  {
    path: 'users/new',
    title: 'Nuevo usuario | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/users/user-form/user-form.component').then(
        (module) => module.UserFormComponent,
      ),
  },
  {
    path: 'users/:id/edit',
    title: 'Editar usuario | FarmeORT',
    canActivate: [roleGuard(UserRole.Administrator)],
    loadComponent: () =>
      import('./features/users/user-form/user-form.component').then(
        (module) => module.UserFormComponent,
      ),
  },
  {
    path: '**',
    title: 'Página no encontrada | FarmeORT',
    loadComponent: () =>
      import('./shell/not-found/not-found.component').then((module) => module.NotFoundComponent),
  },
];
