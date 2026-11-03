import { Routes } from '@angular/router';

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
    path: '**',
    title: 'Página no encontrada | FarmeORT',
    loadComponent: () =>
      import('./shell/not-found/not-found.component').then((module) => module.NotFoundComponent),
  },
];
