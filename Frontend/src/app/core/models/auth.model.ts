import { RoleDto, StatusDto } from './api.model';

export interface LoginRequest {
  username: string;
  password: string;
}

/** Datos del usuario que devuelve el login. El token es JWE y no se decodifica en el cliente. */
export interface AuthUser {
  id: number;
  username: string;
  firstName: string;
  lastName: string;
  email: string;
  role: RoleDto;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  user: AuthUser;
}

export interface UserProfile extends AuthUser {
  identification: string;
  status: StatusDto;
  createdAt: string;
  lastLoginAt?: string | null;
}

export interface ForgotPasswordRequest {
  email: string;
}

export interface ResetPasswordRequest {
  token: string;
  newPassword: string;
}
