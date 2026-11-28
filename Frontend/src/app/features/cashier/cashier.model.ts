import { StatusDto, UserSummaryDto } from '../../core/models/api.model';
import { PaymentMethodDto } from '../../shared/data-access/catalog.model';
import { TurnDto } from '../../shared/data-access/turn.model';

export interface ClientRefDto {
  id: number;
  fullName: string;
  identification: string;
}

export interface AttentionDto {
  id: number;
  turn: TurnDto;
  client: ClientRefDto;
  attentionType: StatusDto;
  status: StatusDto;
  cashier: UserSummaryDto;
  startedAt: string;
  finishedAt?: string | null;
  notes?: string | null;
}

export interface StartAttentionRequest {
  turnId: number;
  clientId: number;
}

export interface FinishAttentionRequest {
  attended: boolean;
  notes?: string;
}

export type ContractStatusCode = 'VIG' | 'SUS' | 'REN' | 'CAN';

/** Un contrato está activo si está vigente o en renovación de servicio. */
export const ACTIVE_CONTRACT_STATUSES: readonly string[] = ['VIG', 'REN'];

export interface ContractDto {
  id: number;
  client: ClientRefDto;
  service: { id: number; name: string; speedMbps: number; price: number };
  paymentMethod: PaymentMethodDto;
  status: StatusDto;
  startDate: string;
  endDate: string;
  previousContractId?: number | null;
}

export interface CreateContractRequest {
  clientId: number;
  serviceId: number;
  paymentMethodId: number;
}

export interface PaymentDto {
  id: number;
  paymentDate: string;
  amount: number;
  reference?: string | null;
  contractId: number;
  client: ClientRefDto;
  serviceName: string;
  paymentMethod: PaymentMethodDto;
  cashier: UserSummaryDto;
}

export interface CreatePaymentRequest {
  contractId: number;
  amount: number;
  paymentMethodId?: number;
  reference?: string;
}
