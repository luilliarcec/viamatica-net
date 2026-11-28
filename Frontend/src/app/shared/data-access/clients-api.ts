import { HttpClient, HttpContext } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { SKIP_ERROR_TOAST } from '../../core/http/http-context';
import { BulkUploadResult, PagedResult } from '../../core/models/api.model';
import { ClientDto, ClientQuery, ClientStatusCode, CreateClientRequest, UpdateClientRequest } from './client.model';
import { toHttpParams } from './http-params';

/** Endpoints de clientes (`/api/clients`), usados por los módulos de clientes y de caja. */
@Service()
export class ClientsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_URL)}/clients`;

  list(query: ClientQuery): Observable<PagedResult<ClientDto>> {
    const params = toHttpParams({ ...query });
    return this.http.get<PagedResult<ClientDto>>(this.baseUrl, { params });
  }

  get(id: number): Observable<ClientDto> {
    return this.http.get<ClientDto>(`${this.baseUrl}/${id}`);
  }

  /** Busca por identificación. Un 404 es un resultado esperado (cliente no registrado). */
  findByIdentification(identification: string): Observable<ClientDto> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.http.get<ClientDto>(`${this.baseUrl}/by-identification/${encodeURIComponent(identification)}`, {
      context,
    });
  }

  create(request: CreateClientRequest): Observable<ClientDto> {
    return this.http.post<ClientDto>(this.baseUrl, request);
  }

  update(id: number, request: UpdateClientRequest): Observable<ClientDto> {
    return this.http.put<ClientDto>(`${this.baseUrl}/${id}`, request);
  }

  changeStatus(id: number, status: ClientStatusCode): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/status`, { status });
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  bulkUpload(file: File): Observable<BulkUploadResult> {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.http.post<BulkUploadResult>(`${this.baseUrl}/bulk`, body);
  }
}
