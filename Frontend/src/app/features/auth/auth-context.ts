import { HttpContext, HttpContextToken } from '@angular/common/http';

export const AUTH_REQUIRED = new HttpContextToken<boolean>(() => false);

export function authRequired(): { context: HttpContext } {
  return { context: new HttpContext().set(AUTH_REQUIRED, true) };
}
