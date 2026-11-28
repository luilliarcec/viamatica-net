import { PageQuery, StatusDto, UserSummaryDto } from '../../core/models/api.model';

export type TurnStatusCode = 'PEN' | 'ENA' | 'ATE' | 'CAN';

/** Estados del turno definidos en el diseño (D8). La API no expone un catálogo para ellos. */
export const TURN_STATUSES: readonly StatusDto[] = [
  { code: 'PEN', description: 'Pendiente' },
  { code: 'ENA', description: 'En atención' },
  { code: 'ATE', description: 'Atendido' },
  { code: 'CAN', description: 'Cancelado' },
];

export interface TurnDto {
  id: number;
  code: string;
  createdAt: string;
  cash: { id: number; description: string };
  attentionType: StatusDto;
  status: StatusDto;
  assignedBy: UserSummaryDto;
}

export interface TurnQuery extends PageQuery {
  cashId?: number | null;
  date?: string;
  status?: TurnStatusCode | '';
}
