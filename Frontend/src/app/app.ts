import { Component, inject } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterOutlet } from '@angular/router';
import { LoadingStore } from './core/ui/loading-store';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, MatProgressBarModule],
  template: `
    @if (loading.isLoading()) {
      <mat-progress-bar class="global-loading" mode="indeterminate" aria-label="Procesando solicitud" />
    }
    <router-outlet />
  `,
  styles: `
    .global-loading {
      position: fixed;
      inset: 0 0 auto 0;
      z-index: 2000;
    }
  `,
})
export class App {
  protected readonly loading = inject(LoadingStore);
}
