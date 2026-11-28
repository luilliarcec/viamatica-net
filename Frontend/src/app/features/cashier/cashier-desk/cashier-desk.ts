import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { Observable, filter, switchMap } from 'rxjs';
import { SessionStore } from '../../../core/auth/session-store';
import { Notifier } from '../../../core/ui/notifier';
import { PageHeader } from '../../../shared/components/page-header';
import { CashDto } from '../../../shared/data-access/cash.model';
import { CashesApi } from '../../../shared/data-access/cashes-api';
import { ClientDto } from '../../../shared/data-access/client.model';
import { TurnDto } from '../../../shared/data-access/turn.model';
import { CashierApi } from '../cashier-api';
import { AttentionPanel } from '../components/attention-panel';
import { CashSelector } from '../components/cash-selector';
import { ClientLookupDialog } from '../components/client-lookup-dialog';
import { TurnQueue } from '../components/turn-queue';

/**
 * Procesos de caja del cajero: abrir su caja (uso exclusivo), atender la cola de turnos
 * y realizar los trámites del cliente dentro de la atención.
 */
@Component({
  selector: 'app-cashier-desk',
  imports: [MatButtonModule, PageHeader, CashSelector, TurnQueue, AttentionPanel],
  template: `
    <section class="page">
      <app-page-header title="Procesos de caja" subtitle="Abre tu caja, atiende los turnos y registra los trámites del cliente.">
        <button matButton="outlined" type="button" (click)="refreshAll()">
          <span class="material-symbols-outlined" aria-hidden="true">refresh</span>
          Actualizar
        </button>
      </app-page-header>

      <div class="layout">
        <div class="side">
          <app-cash-selector
            [cashes]="cashList()"
            [userId]="userId()"
            [busy]="!!currentAttention()"
            [hasOpenCash]="!!openCash()"
            (openCash)="open($event)"
            (closeCash)="close($event)"
          />
          @if (openCash(); as cash) {
            <app-turn-queue
              [turns]="queueList()"
              [cashName]="cash.description"
              [canAttend]="!currentAttention()"
              (attend)="attend($event)"
              (refresh)="queue.reload()"
            />
          }
        </div>

        <div class="main">
          @if (currentAttention(); as attention) {
            <app-attention-panel [attention]="attention" (finished)="onFinished()" />
          } @else {
            <div class="surface placeholder">
              <span class="material-symbols-outlined" aria-hidden="true">support_agent</span>
              @if (openCash()) {
                <p>Selecciona <strong>Atender</strong> en un turno de la cola para iniciar la atención.</p>
              } @else {
                <p>Abre una de tus cajas para ver la cola de turnos.</p>
              }
            </div>
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    .layout {
      display: grid;
      grid-template-columns: minmax(320px, 400px) 1fr;
      gap: 16px;
      align-items: start;
    }
    .side {
      display: flex;
      flex-direction: column;
      gap: 16px;
    }
    .placeholder {
      display: flex;
      flex-direction: column;
      align-items: center;
      padding: 48px 16px;
      text-align: center;
      color: var(--mat-sys-on-surface-variant);
      .material-symbols-outlined {
        font-size: 56px;
      }
    }
    @media (max-width: 959px) {
      .layout {
        grid-template-columns: 1fr;
      }
    }
  `,
})
export class CashierDesk {
  private readonly cashesApi = inject(CashesApi);
  private readonly cashierApi = inject(CashierApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly session = inject(SessionStore);

  protected readonly userId = computed(() => this.session.user()?.id ?? null);

  protected readonly myCashes = rxResource({ stream: () => this.cashesApi.mine(), defaultValue: [] });
  protected readonly cashList = computed(() => (this.myCashes.hasValue() ? this.myCashes.value() : []));
  protected readonly openCash = computed(() =>
    this.cashList().find((cash) => cash.isOpen && cash.openedBy?.id === this.userId()),
  );

  protected readonly queue = rxResource({
    params: () => this.openCash()?.id,
    stream: () => this.cashierApi.queue(),
    defaultValue: [],
  });
  protected readonly queueList = computed(() => (this.queue.hasValue() ? this.queue.value() : []));

  protected readonly current = rxResource({ stream: () => this.cashierApi.currentAttention(), defaultValue: null });
  protected readonly currentAttention = computed(() => (this.current.hasValue() ? this.current.value() : null));

  protected open(cash: CashDto): void {
    this.cashesApi.open(cash.id).subscribe(() => {
      this.notifier.success(`${cash.description} abierta. Ya puedes atender turnos.`);
      this.myCashes.reload();
    });
  }

  protected close(cash: CashDto): void {
    this.cashesApi.close(cash.id).subscribe(() => {
      this.notifier.success(`${cash.description} cerrada.`);
      this.myCashes.reload();
    });
  }

  protected attend(turn: TurnDto): void {
    this.dialog
      .open<ClientLookupDialog, TurnDto, ClientDto>(ClientLookupDialog, { data: turn, width: '600px' })
      .afterClosed()
      .pipe(
        filter((client): client is ClientDto => !!client),
        switchMap((client) => this.startAttention(turn, client)),
      )
      .subscribe(() => {
        this.notifier.success(`Atención del turno ${turn.code} iniciada.`);
        this.current.reload();
        this.queue.reload();
      });
  }

  protected onFinished(): void {
    this.current.reload();
    this.queue.reload();
  }

  protected refreshAll(): void {
    this.myCashes.reload();
    this.queue.reload();
    this.current.reload();
  }

  private startAttention(turn: TurnDto, client: ClientDto): Observable<unknown> {
    return this.cashierApi.startAttention({ turnId: turn.id, clientId: client.id });
  }
}
