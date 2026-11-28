import { PageQuery, RoleDto, StatusDto, UserSummaryDto } from './api.model';

export type UserStatusCode = 'ACT' | 'INA' | 'BLO' | 'PEN';

/** Usuario interno (administrador, gestor o cajero), según `UserDto` del contrato. */
export interface UserDto {
  id: number;
  username: string;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  identification: string;
  role: RoleDto;
  status: StatusDto;
  createdAt: string;
  createdBy?: UserSummaryDto | null;
  approvedBy?: UserSummaryDto | null;
  approvedAt?: string | null;
  lastLoginAt?: string | null;
}

export interface UserQuery extends PageQuery {
  roleId?: number | null;
  status?: UserStatusCode | '';
}

export interface CreateUserRequest {
  username: string;
  password: string;
  email: string;
  identification: string;
  firstName: string;
  lastName: string;
  roleId: number;
}

export type UpdateUserRequest = Omit<CreateUserRequest, 'username' | 'password'>;
