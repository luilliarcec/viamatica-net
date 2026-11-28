import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { TurnDto } from '../../../shared/data-access/turn.model';

/** Cola de turnos pendientes de la caja abierta. */
@Component({
  selector: 'app-turn-queue',
  imports: [DatePipe, MatButtonModule],
  template: `
    <section class="surface" aria-labelledby="queue-title">
      <div class="toolbar-row">
        <h2 id="queue-title">Cola de turnos — {{ cashName() }}</h2>
        <span class="spacer"></span>
        <button matIconButton type="button" (click)="refresh.emit()" aria-label="Actualizar la cola">
          <span class="material-symbols-outlined" aria-hidden="true">refresh</span>
        </button>
      </div>
      <ol class="queue">
        @for (turn of turns(); track turn.id; let first = $first) {
          <li [class.next]="first">
            <strong class="code">{{ turn.code }}</strong>
            <div class="info">
              <span>{{ turn.attentionType.description }}</span>
              <span class="muted">Asignado {{ turn.createdAt | date: 'shortTime' }} por {{ turn.assignedBy.fullName }}</span>
            </div>
            <button
              [matButton]="first ? 'filled' : 'outlined'"
              type="button"
              (click)="attend.emit(turn)"
              [disabled]="!canAttend()"
            >
              Atender
            </button>
          </li>
        } @empty {
          <li class="muted empty">No hay turnos pendientes en esta caja.</li>
        }
      </ol>
      @if (!canAttend() && turns().length > 0) {
        <p class="muted hint">Finaliza la atención en curso para llamar al siguiente turno.</p>
      }
    </section>
  `,
  styles: `
    h2 {
      margin: 0;
      font: var(--mat-sys-title-medium);
    }
    .queue {
      list-style: none;
      margin: 8px 0 0;
      padding: 0;
      li {
        display: flex;
        align-items: center;
        gap: 12px;
        padding: 10px 8px;
        border-radius: 8px;
      }
      li.next {
        background: var(--mat-sys-primary-container);
        color: var(--mat-sys-on-primary-container);
      }
      .empty {
        padding: 16px 8px;
      }
    }
    .code {
      min-width: 72px;
      font-family: 'Roboto Mono', ui-monospace, monospace;
      font-size: 18px;
    }
    .info {
      flex: 1;
      display: flex;
      flex-direction: column;
    }
    .hint {
      margin: 8px 0 0;
    }
  `,
})
export class TurnQueue {
  readonly turns = input.required<TurnDto[]>();
  readonly cashName = input('');
  readonly canAttend = input(true);

  readonly attend = output<TurnDto>();
  readonly refresh = output<void>();
}
