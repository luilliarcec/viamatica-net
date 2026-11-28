import { UserSummaryDto } from '../../core/models/api.model';

export interface CashDto {
  id: number;
  description: string;
  isActive: boolean;
  isOpen: boolean;
  openedBy?: UserSummaryDto | null;
  openedAt?: string | null;
  assignedUsers: UserSummaryDto[];
}

export interface CreateCashRequest {
  description: string;
}

export interface UpdateCashRequest {
  description: string;
  isActive: boolean;
}
