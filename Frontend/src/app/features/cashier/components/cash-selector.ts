import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { CashDto } from '../../../shared/data-access/cash.model';

/** Cajas asignadas al cajero con la acción de abrir o cerrar (uso exclusivo). */
@Component({
  selector: 'app-cash-selector',
  imports: [DatePipe, MatButtonModule],
  template: `
    <section class="surface" aria-labelledby="my-cashes-title">
      <h2 id="my-cashes-title">Mis cajas</h2>
      <ul class="cashes">
        @for (cash of cashes(); track cash.id) {
          <li>
            <span class="material-symbols-outlined icon" aria-hidden="true">point_of_sale</span>
            <div class="info">
              <strong>{{ cash.description }}</strong>
              @if (!cash.isActive) {
                <span class="status-chip">Inactiva</span>
              } @else if (cash.isOpen && cash.openedBy?.id === userId()) {
                <span class="status-chip ok">Abierta por ti desde {{ cash.openedAt | date: 'shortTime' }}</span>
              } @else if (cash.isOpen) {
                <span class="status-chip warn">En uso por {{ cash.openedBy?.fullName ?? 'otro cajero' }}</span>
              } @else {
                <span class="status-chip">Cerrada</span>
              }
            </div>
            @if (cash.isOpen && cash.openedBy?.id === userId()) {
              <button matButton="outlined" type="button" (click)="closeCash.emit(cash)" [disabled]="busy()">
                Cerrar caja
              </button>
            } @else {
              <button
                matButton="filled"
                type="button"
                (click)="openCash.emit(cash)"
                [disabled]="!cash.isActive || cash.isOpen || hasOpenCash()"
              >
                Abrir caja
              </button>
            }
          </li>
        } @empty {
          <li class="muted">No tienes cajas asignadas. Pide a un gestor que te asigne una.</li>
        }
      </ul>
      @if (busy()) {
        <p class="muted hint">Finaliza la atención en curso antes de cerrar la caja.</p>
      }
    </section>
  `,
  styles: `
    h2 {
      margin: 0 0 8px;
      font: var(--mat-sys-title-medium);
    }
    .cashes {
      list-style: none;
      margin: 0;
      padding: 0;
      li {
        display: flex;
        align-items: center;
        gap: 12px;
        padding: 10px 0;
        border-bottom: 1px solid var(--mat-sys-outline-variant);
      }
      li:last-child {
        border-bottom: 0;
      }
    }
    .icon {
      color: var(--mat-sys-primary);
    }
    .info {
      flex: 1;
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: 4px;
    }
    .hint {
      margin: 8px 0 0;
    }
  `,
})
export class CashSelector {
  readonly cashes = input.required<CashDto[]>();
  readonly userId = input.required<number | null>();
  /** Hay una atención en curso: no se puede cerrar la caja. */
  readonly busy = input(false);
  readonly hasOpenCash = input(false);

  readonly openCash = output<CashDto>();
  readonly closeCash = output<CashDto>();
}
