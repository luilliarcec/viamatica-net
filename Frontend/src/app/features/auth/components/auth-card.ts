import { Component, input } from '@angular/core';

/** Marco visual común de las pantallas públicas de autenticación. */
@Component({
  selector: 'app-auth-card',
  template: `
    <main class="auth-page">
      <section class="card" [attr.aria-labelledby]="'auth-title'">
        <div class="brand">
          <span class="material-symbols-outlined" aria-hidden="true">router</span>
          <span>Viamatica · Gestión de caja</span>
        </div>
        <h1 id="auth-title">{{ title() }}</h1>
        @if (subtitle()) {
          <p class="muted">{{ subtitle() }}</p>
        }
        <ng-content />
      </section>
    </main>
  `,
  styles: `
    .auth-page {
      min-height: 100vh;
      display: grid;
      place-items: center;
      padding: 24px 16px;
      background:
        radial-gradient(circle at 10% 10%, var(--mat-sys-primary-container) 0, transparent 45%),
        radial-gradient(circle at 90% 90%, var(--mat-sys-tertiary-container) 0, transparent 45%),
        var(--mat-sys-surface-container-low);
    }
    .card {
      width: min(420px, 100%);
      padding: 32px 28px;
      border-radius: 20px;
      background: var(--mat-sys-surface);
      box-shadow: var(--mat-sys-level3);
    }
    .brand {
      display: flex;
      align-items: center;
      gap: 8px;
      color: var(--mat-sys-primary);
      font-weight: 500;
    }
    h1 {
      margin: 20px 0 4px;
      font: var(--mat-sys-headline-small);
    }
    p {
      margin: 0 0 20px;
    }
  `,
})
export class AuthCard {
  readonly title = input.required<string>();
  readonly subtitle = input('');
}
