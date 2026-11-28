export interface UserIndicators {
  total: number;
  active: number;
  inactive: number;
  blocked: number;
  pending: number;
  withActiveSession: number;
  withoutActiveSession: number;
}

export interface CashIndicator {
  cashId: number;
  description: string;
  isActive: boolean;
  isOpen: boolean;
  turnsCreated: number;
  turnsAttended: number;
  turnsCancelled: number;
}

export interface CashierIndicator {
  userId: number;
  username: string;
  fullName: string;
  attentions: number;
  attended: number;
  cancelled: number;
}

export interface GestorIndicator {
  userId: number;
  username: string;
  fullName: string;
  turnsAssigned: number;
  turnsAttended: number;
}

export interface DashboardIndicators {
  from: string;
  to: string;
  users: UserIndicators;
  cashes: CashIndicator[];
  cashiers: CashierIndicator[];
  gestors: GestorIndicator[];
}

export interface DateRange {
  from: Date;
  to: Date;
}
