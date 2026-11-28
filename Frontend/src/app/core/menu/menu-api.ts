import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { API_URL } from '../config/api-url';
import { MenuItem } from '../models/menu.model';

/** Menú del usuario autenticado, almacenado en la base de datos y filtrado por rol en la API. */
@Service()
export class MenuApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_URL)}/menu`;

  load(): Observable<MenuItem[]> {
    return this.http
      .get<MenuItem[]>(this.url)
      .pipe(map((items) => [...items].sort((a, b) => a.order - b.order)));
  }
}
