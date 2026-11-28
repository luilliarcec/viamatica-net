import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { RoleDto, StatusDto } from '../../core/models/api.model';
import { PaymentMethodDto, ServiceDto } from './catalog.model';

/** Catálogos de solo lectura usados por varios módulos. */
@Service()
export class CatalogsApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(API_URL);

  roles(): Observable<RoleDto[]> {
    return this.http.get<RoleDto[]>(`${this.apiUrl}/roles`);
  }

  userStatuses(): Observable<StatusDto[]> {
    return this.http.get<StatusDto[]>(`${this.apiUrl}/catalogs/user-statuses`);
  }

  attentionTypes(): Observable<StatusDto[]> {
    return this.http.get<StatusDto[]>(`${this.apiUrl}/catalogs/attention-types`);
  }

  attentionStatuses(): Observable<StatusDto[]> {
    return this.http.get<StatusDto[]>(`${this.apiUrl}/catalogs/attention-statuses`);
  }

  contractStatuses(): Observable<StatusDto[]> {
    return this.http.get<StatusDto[]>(`${this.apiUrl}/catalogs/contract-statuses`);
  }

  services(): Observable<ServiceDto[]> {
    return this.http.get<ServiceDto[]>(`${this.apiUrl}/services`);
  }

  paymentMethods(): Observable<PaymentMethodDto[]> {
    return this.http.get<PaymentMethodDto[]>(`${this.apiUrl}/payment-methods`);
  }
}
