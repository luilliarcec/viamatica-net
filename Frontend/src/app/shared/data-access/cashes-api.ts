import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { CashDto, CreateCashRequest, UpdateCashRequest } from './cash.model';

/** Endpoints de cajas (`/api/cashes`), usados por los módulos de cajas, turnos y caja del cajero. */
@Service()
export class CashesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_URL)}/cashes`;

  list(): Observable<CashDto[]> {
    return this.http.get<CashDto[]>(this.baseUrl);
  }

  mine(): Observable<CashDto[]> {
    return this.http.get<CashDto[]>(`${this.baseUrl}/mine`);
  }

  create(request: CreateCashRequest): Observable<CashDto> {
    return this.http.post<CashDto>(this.baseUrl, request);
  }

  update(id: number, request: UpdateCashRequest): Observable<CashDto> {
    return this.http.put<CashDto>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  assignUser(id: number, userId: number): Observable<CashDto> {
    return this.http.post<CashDto>(`${this.baseUrl}/${id}/users`, { userId });
  }

  removeUser(id: number, userId: number): Observable<CashDto> {
    return this.http.delete<CashDto>(`${this.baseUrl}/${id}/users/${userId}`);
  }

  open(id: number): Observable<CashDto> {
    return this.http.post<CashDto>(`${this.baseUrl}/${id}/open`, null);
  }

  close(id: number): Observable<CashDto> {
    return this.http.post<CashDto>(`${this.baseUrl}/${id}/close`, null);
  }
}
