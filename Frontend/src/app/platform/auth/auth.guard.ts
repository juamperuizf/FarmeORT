import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from './session.store';

export const guestGuard: CanActivateFn = () =>
  inject(SessionStore).current ? inject(Router).createUrlTree(['/tournaments']) : true;
