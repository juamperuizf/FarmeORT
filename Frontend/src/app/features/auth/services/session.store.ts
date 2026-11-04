import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';
import { LoginResponse, Session } from '../models/auth.model';
import { UserRole } from '../models/user-role';

const storageKey = 'farmeort.session';

@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly state = new BehaviorSubject<Session | null>(null);
  private expirationTimer?: ReturnType<typeof setTimeout>;

  readonly session$ = this.state.asObservable();

  constructor() {
    this.update(this.restore());
  }

  get current(): Session | null {
    const session = this.state.value;
    return session && session.expiresAt > Date.now() ? session : null;
  }

  start(response: LoginResponse): void {
    const session = this.parse(response);
    if (!session) {
      throw new Error('La respuesta de ingreso no contiene una sesión válida.');
    }

    sessionStorage.setItem(storageKey, JSON.stringify(response));
    this.update(session);
  }

  clear(): void {
    this.update(null);
    this.removeStored();
  }

  private restore(): Session | null {
    try {
      const stored = sessionStorage.getItem(storageKey);
      const session = stored ? this.parse(JSON.parse(stored)) : null;
      if (!session) {
        this.removeStored();
      }
      return session;
    } catch {
      this.removeStored();
      return null;
    }
  }

  private removeStored(): void {
    try {
      sessionStorage.removeItem(storageKey);
    } catch {
      // El cierre en memoria también debe funcionar si el navegador bloquea el almacenamiento.
    }
  }

  private parse(value: unknown): Session | null {
    if (!value || typeof value !== 'object') {
      return null;
    }

    const candidate = value as Partial<LoginResponse>;
    if (
      typeof candidate.token !== 'string' ||
      typeof candidate.userId !== 'string' ||
      !candidate.userId ||
      !Object.values(UserRole).includes(candidate.role as UserRole)
    ) {
      return null;
    }

    try {
      const parts = candidate.token.split('.');
      if (parts.length !== 3) {
        return null;
      }
      const payload = JSON.parse(atob(parts[1].replace(/-/g, '+').replace(/_/g, '/')));
      const expiresAt = payload.exp * 1000;
      if (
        typeof payload.exp !== 'number' ||
        !Number.isFinite(expiresAt) ||
        expiresAt <= Date.now()
      ) {
        return null;
      }
      return { ...(candidate as LoginResponse), expiresAt };
    } catch {
      return null;
    }
  }

  private update(session: Session | null): void {
    clearTimeout(this.expirationTimer);
    this.state.next(session);
    if (session) {
      this.expirationTimer = setTimeout(() => this.clear(), session.expiresAt - Date.now());
    }
  }
}
