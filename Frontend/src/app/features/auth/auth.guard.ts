import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from './services/session.store';
import { UserRole } from './models/user-role';

export const guestGuard: CanActivateFn = () =>
  inject(SessionStore).current ? inject(Router).createUrlTree(['/tournaments']) : true;

export const authGuard: CanActivateFn = (_route, state) =>
  inject(SessionStore).current
    ? true
    : inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });

export function roleGuard(...roles: UserRole[]): CanActivateFn {
  return (_route, state) => {
    const session = inject(SessionStore).current;
    if (!session) {
      return inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
    }
    return roles.includes(session.role) ? true : inject(Router).createUrlTree(['/tournaments']);
  };
}
