import { Component, input } from '@angular/core';

/** Tarjeta de indicador numérico. */
@Component({
  selector: 'app-stat-card',
  template: `
    <article [class]="'stat ' + tone()">
      <span class="material-symbols-outlined" aria-hidden="true">{{ icon() }}</span>
      <div>
        <p class="value">{{ value() }}</p>
        <p class="label">{{ label() }}</p>
      </div>
    </article>
  `,
  styles: `
    .stat {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 14px 16px;
      border-radius: var(--app-radius);
      background: var(--mat-sys-surface);
      box-shadow: var(--mat-sys-level1);
      border-left: 4px solid var(--mat-sys-primary);
      .material-symbols-outlined {
        font-size: 30px;
        color: var(--mat-sys-primary);
      }
      &.ok {
        border-left-color: var(--app-success);
        .material-symbols-outlined { color: var(--app-success); }
      }
      &.warn {
        border-left-color: var(--app-warning);
        .material-symbols-outlined { color: var(--app-warning); }
      }
      &.danger {
        border-left-color: var(--app-error);
        .material-symbols-outlined { color: var(--app-error); }
      }
    }
    p {
      margin: 0;
    }
    .value {
      font-size: 26px;
      font-weight: 500;
    }
    .label {
      font-size: 13px;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class StatCard {
  readonly label = input.required<string>();
  readonly value = input.required<number>();
  readonly icon = input('insights');
  readonly tone = input<'' | 'ok' | 'warn' | 'danger'>('');
}
