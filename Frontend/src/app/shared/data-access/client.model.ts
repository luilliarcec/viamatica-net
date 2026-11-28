import { PageQuery, StatusDto } from '../../core/models/api.model';

export type ClientStatusCode = 'ACT' | 'INA';

export interface ClientDto {
  id: number;
  firstName: string;
  lastName: string;
  fullName: string;
  identification: string;
  email: string;
  phoneNumber: string;
  address: string;
  referenceAddress: string;
  status: StatusDto;
  createdAt: string;
}

export interface ClientQuery extends PageQuery {
  status?: ClientStatusCode | '';
}

export interface CreateClientRequest {
  firstName: string;
  lastName: string;
  identification: string;
  email: string;
  phoneNumber: string;
  address: string;
  referenceAddress: string;
}

export type UpdateClientRequest = Omit<CreateClientRequest, 'identification'>;
