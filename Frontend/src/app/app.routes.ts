import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './platform/auth/auth.guard';
import { UserRole } from './platform/auth/user-role';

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
      import('./features/authentication/login/login.component').then(
        (module) => module.LoginComponent,
      ),
  },
  {
    path: 'register',
    title: 'Crear cuenta | FarmeORT',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./features/authentication/register/register.component').then(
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
    path: 'repertoire',
    title: 'Mis skills | FarmeORT',
    canActivate: [roleGuard(UserRole.Player)],
    loadComponent: () =>
      import('./features/repertoire/repertoire.component').then(
        (module) => module.RepertoireComponent,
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
