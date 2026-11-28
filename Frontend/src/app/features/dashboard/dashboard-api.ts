import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { toHttpParams, toIsoDate } from '../../shared/data-access/http-params';
import { DashboardIndicators, DateRange } from './dashboard.model';

@Service()
export class DashboardApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_URL)}/reports/dashboard`;

  indicators(range: DateRange): Observable<DashboardIndicators> {
    const params = toHttpParams({ from: toIsoDate(range.from), to: toIsoDate(range.to) });
    return this.http.get<DashboardIndicators>(this.url, { params });
  }
}
