import { Routes } from '@angular/router';
import { guestGuard } from './platform/auth/auth.guard';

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
    path: '**',
    title: 'Página no encontrada | FarmeORT',
    loadComponent: () =>
      import('./shell/not-found/not-found.component').then((module) => module.NotFoundComponent),
  },
];
