import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { BulkUploadResult, PagedResult } from '../../core/models/api.model';
import {
  CreateUserRequest,
  UpdateUserRequest,
  UserDto,
  UserQuery,
  UserStatusCode,
} from '../../core/models/user.model';
import { toHttpParams } from '../../shared/data-access/http-params';

/** Endpoints de usuarios (`/api/users`). */
@Service()
export class UsersApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_URL)}/users`;

  list(query: UserQuery): Observable<PagedResult<UserDto>> {
    return this.http.get<PagedResult<UserDto>>(this.baseUrl, { params: toHttpParams({ ...query }) });
  }

  pendingApproval(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>(`${this.baseUrl}/pending-approval`);
  }

  create(request: CreateUserRequest): Observable<UserDto> {
    return this.http.post<UserDto>(this.baseUrl, request);
  }

  update(id: number, request: UpdateUserRequest): Observable<UserDto> {
    return this.http.put<UserDto>(`${this.baseUrl}/${id}`, request);
  }

  changeStatus(id: number, status: Exclude<UserStatusCode, 'PEN'>): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/status`, { status });
  }

  approve(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/approve`, null);
  }

  reject(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/reject`, null);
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
