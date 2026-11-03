import { UserRole } from './user-role';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  userId: string;
  role: UserRole;
}

export interface Session extends LoginResponse {
  expiresAt: number;
}

export interface RegisterPlayerRequest {
  name: string;
  lastName: string;
  email: string;
  nickname: string;
  password: string;
  birthDate: string;
}

export interface PlayerResponse {
  id: string;
  name: string;
  lastName: string;
  email: string;
  nickname: string;
  elo: number;
}
