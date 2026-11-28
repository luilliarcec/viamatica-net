import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/config/api-url';
import { WelcomeSummary } from './welcome.model';

@Service()
export class WelcomeApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_URL)}/reports/welcome`;

  summary(): Observable<WelcomeSummary> {
    return this.http.get<WelcomeSummary>(this.url);
  }
}
