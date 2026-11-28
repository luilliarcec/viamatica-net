import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { UserDto } from '../../core/models/user.model';

/** Consulta de cajeros activos (`GET /api/users/cashiers`) para la asignación a cajas. */
@Service()
export class CashiersLookupApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_URL)}/users/cashiers`;

  activeCashiers(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>(this.url);
  }
}
