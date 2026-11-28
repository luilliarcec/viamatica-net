import { RoleDto } from '../../core/models/api.model';
import { UserDto } from '../../core/models/user.model';

export interface WelcomeSummary {
  user: {
    id: number;
    username: string;
    firstName: string;
    lastName: string;
    email: string;
    role: RoleDto;
    lastLoginAt?: string | null;
  };
  attendedTurnsToday: number;
  pendingApprovalUsers: UserDto[];
}
