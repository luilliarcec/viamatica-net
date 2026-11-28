import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { PagedResult } from '../../core/models/api.model';
import { toHttpParams } from '../../shared/data-access/http-params';
import { TurnDto } from '../../shared/data-access/turn.model';
import {
  AttentionDto,
  ContractDto,
  CreateContractRequest,
  CreatePaymentRequest,
  FinishAttentionRequest,
  PaymentDto,
  StartAttentionRequest,
} from './cashier.model';

/** Endpoints que usa el cajero durante la atención: cola, atenciones, contratos y pagos. */
@Service()
export class CashierApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(API_URL);

  queue(): Observable<TurnDto[]> {
    return this.http.get<TurnDto[]>(`${this.apiUrl}/turns/queue`);
  }

  /** Atención en curso del cajero; la API responde 204 (cuerpo nulo) si no hay ninguna. */
  currentAttention(): Observable<AttentionDto | null> {
    return this.http.get<AttentionDto | null>(`${this.apiUrl}/attentions/current`);
  }

  startAttention(request: StartAttentionRequest): Observable<AttentionDto> {
    return this.http.post<AttentionDto>(`${this.apiUrl}/attentions`, request);
  }

  finishAttention(id: number, request: FinishAttentionRequest): Observable<AttentionDto> {
    return this.http.post<AttentionDto>(`${this.apiUrl}/attentions/${id}/finish`, request);
  }

  contracts(clientId: number): Observable<PagedResult<ContractDto>> {
    const params = toHttpParams({ clientId, page: 1, pageSize: 50 });
    return this.http.get<PagedResult<ContractDto>>(`${this.apiUrl}/contracts`, { params });
  }

  createContract(request: CreateContractRequest): Observable<ContractDto> {
    return this.http.post<ContractDto>(`${this.apiUrl}/contracts`, request);
  }

  changeService(contractId: number, serviceId: number): Observable<ContractDto> {
    return this.http.post<ContractDto>(`${this.apiUrl}/contracts/${contractId}/change-service`, { serviceId });
  }

  changePaymentMethod(contractId: number, paymentMethodId: number): Observable<ContractDto> {
    return this.http.post<ContractDto>(`${this.apiUrl}/contracts/${contractId}/change-payment-method`, {
      paymentMethodId,
    });
  }

  cancelContract(contractId: number): Observable<ContractDto> {
    return this.http.post<ContractDto>(`${this.apiUrl}/contracts/${contractId}/cancel`, null);
  }

  payments(clientId: number): Observable<PagedResult<PaymentDto>> {
    const params = toHttpParams({ clientId, page: 1, pageSize: 10 });
    return this.http.get<PagedResult<PaymentDto>>(`${this.apiUrl}/payments`, { params });
  }

  createPayment(request: CreatePaymentRequest): Observable<PaymentDto> {
    return this.http.post<PaymentDto>(`${this.apiUrl}/payments`, request);
  }
}
