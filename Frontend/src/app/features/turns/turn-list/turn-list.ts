import { DatePipe } from '@angular/common';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { filter, switchMap } from 'rxjs';
import { EMPTY_PAGE } from '../../../core/models/api.model';
import { Notifier } from '../../../core/ui/notifier';
import { confirmAction } from '../../../shared/components/confirm-dialog';
import { PageHeader } from '../../../shared/components/page-header';
import { StatusChip } from '../../../shared/components/status-chip';
import { CashesApi } from '../../../shared/data-access/cashes-api';
import { toIsoDate } from '../../../shared/data-access/http-params';
import { TURN_STATUSES, TurnDto, TurnStatusCode } from '../../../shared/data-access/turn.model';
import { TurnFormDialog, TurnFormDialogData } from '../components/turn-form-dialog';
import { TurnsApi } from '../turns-api';

/** Asignación de turnos por caja: creación, filtros por caja/fecha/estado, reasignación y baja. */
@Component({
  selector: 'app-turn-list',
  imports: [
    DatePipe,
    MatTableModule,
    MatPaginatorModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatButtonModule,
    MatTooltipModule,
    PageHeader,
    StatusChip,
  ],
  templateUrl: './turn-list.html',
  styleUrl: './turn-list.scss',
})
export class TurnList {
  private readonly turnsApi = inject(TurnsApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);

  protected readonly statuses = TURN_STATUSES;
  protected readonly cashes = toSignal(inject(CashesApi).list(), { initialValue: [] });

  protected readonly cashId = signal<number | null>(null);
  protected readonly date = signal<Date | null>(new Date());
  protected readonly status = signal<TurnStatusCode | ''>('');
  protected readonly pageSize = signal(10);
  protected readonly pageIndex = linkedSignal({
    source: () => [this.cashId(), this.date(), this.status(), this.pageSize()],
    computation: () => 0,
  });

  protected readonly turns = rxResource({
    params: () => {
      const date = this.date();
      return {
        page: this.pageIndex() + 1,
        pageSize: this.pageSize(),
        cashId: this.cashId(),
        date: date ? toIsoDate(date) : '',
        status: this.status(),
      };
    },
    stream: ({ params }) => this.turnsApi.list(params),
    defaultValue: EMPTY_PAGE,
  });
  protected readonly page = computed(() => (this.turns.hasValue() ? this.turns.value() : EMPTY_PAGE));
  protected readonly columns = ['code', 'createdAt', 'cash', 'attentionType', 'status', 'assignedBy', 'actions'];

  protected onPage(event: PageEvent): void {
    this.pageSize.set(event.pageSize);
    this.pageIndex.set(event.pageIndex);
  }

  protected onDateChange(value: Date | null): void {
    this.date.set(value);
  }

  protected openCreate(): void {
    this.openForm({ cashes: this.cashes() });
  }

  protected openReassign(turn: TurnDto): void {
    this.openForm({ cashes: this.cashes(), turn });
  }

  protected remove(turn: TurnDto): void {
    confirmAction(this.dialog, {
      title: 'Eliminar turno',
      message: `¿Eliminar el turno ${turn.code}?`,
      confirmText: 'Eliminar',
      danger: true,
    })
      .pipe(
        filter(Boolean),
        switchMap(() => this.turnsApi.delete(turn.id)),
      )
      .subscribe(() => {
        this.notifier.success(`Turno ${turn.code} eliminado.`);
        this.turns.reload();
      });
  }

  private openForm(data: TurnFormDialogData): void {
    this.dialog
      .open(TurnFormDialog, { data, width: '480px' })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.turns.reload());
  }
}
