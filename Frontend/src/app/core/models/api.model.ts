/** Tipos compartidos del contrato de la API (ver design.md, sección "API contract"). */

export type RoleCode = 'ADMIN' | 'GESTOR' | 'CAJERO';

export interface RoleDto {
  id: number;
  code: RoleCode;
  name: string;
}

export interface StatusDto {
  code: string;
  description: string;
}

export interface UserSummaryDto {
  id: number;
  username: string;
  fullName: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface PageQuery {
  page: number;
  pageSize: number;
  search?: string;
}

export interface BulkUploadError {
  row: number;
  message: string;
}

export interface BulkUploadResult {
  totalRows: number;
  created: number;
  failed: number;
  errors: BulkUploadError[];
}

/** Error RFC 7807 que devuelve la API. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
  traceId?: string;
}

export const EMPTY_PAGE: PagedResult<never> = {
  items: [],
  page: 1,
  pageSize: 10,
  totalCount: 0,
  totalPages: 0,
};
