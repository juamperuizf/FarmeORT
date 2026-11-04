import { UserRole } from '../../../platform/auth/user-role';

export interface UserResponse {
  id: string;
  name: string;
  lastName: string;
  email: string;
  nickname: string;
  birthDate: string;
  role: UserRole;
  elo: number;
}

export interface UserQuery {
  name?: string;
  lastName?: string;
  nickname?: string;
  role?: UserRole;
}

export interface CreateUserRequest {
  name: string;
  lastName: string;
  email: string;
  nickname: string;
  password: string;
  birthDate: string;
  role: UserRole;
}

export interface UpdateUserRequest {
  name: string;
  lastName: string;
  email: string;
  nickname: string;
  birthDate: string;
  role: UserRole;
}
