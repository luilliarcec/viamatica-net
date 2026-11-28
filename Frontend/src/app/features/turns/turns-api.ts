import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { PagedResult } from '../../core/models/api.model';
import { toHttpParams } from '../../shared/data-access/http-params';
import { TurnDto, TurnQuery } from '../../shared/data-access/turn.model';

export interface CreateTurnRequest {
  cashId: number;
  attentionTypeCode: string;
}

/** Endpoints de turnos del gestor (`/api/turns`). */
@Service()
export class TurnsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_URL)}/turns`;

  list(query: TurnQuery): Observable<PagedResult<TurnDto>> {
    return this.http.get<PagedResult<TurnDto>>(this.baseUrl, { params: toHttpParams({ ...query }) });
  }

  create(request: CreateTurnRequest): Observable<TurnDto> {
    return this.http.post<TurnDto>(this.baseUrl, request);
  }

  reassign(id: number, cashId: number): Observable<TurnDto> {
    return this.http.put<TurnDto>(`${this.baseUrl}/${id}`, { cashId });
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
