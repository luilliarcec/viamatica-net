import { DatePipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatTooltipModule } from '@angular/material/tooltip';
import { filter, switchMap } from 'rxjs';
import { UserSummaryDto } from '../../../core/models/api.model';
import { Notifier } from '../../../core/ui/notifier';
import { confirmAction } from '../../../shared/components/confirm-dialog';
import { PageHeader } from '../../../shared/components/page-header';
import { CashDto } from '../../../shared/data-access/cash.model';
import { CashesApi } from '../../../shared/data-access/cashes-api';
import { AssignCashierDialog } from '../components/assign-cashier-dialog';
import { CashFormDialog } from '../components/cash-form-dialog';

export const MAX_CASHIERS_PER_CASH = 2;

/** Cajas con sus cajeros asignados; permite crear, editar, eliminar y asignar o quitar cajeros. */
@Component({
  selector: 'app-cash-list',
  imports: [DatePipe, MatButtonModule, MatTooltipModule, PageHeader],
  templateUrl: './cash-list.html',
  styleUrl: './cash-list.scss',
})
export class CashList {
  private readonly cashesApi = inject(CashesApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);

  protected readonly maxCashiers = MAX_CASHIERS_PER_CASH;
  protected readonly cashes = rxResource({ stream: () => this.cashesApi.list(), defaultValue: [] });
  protected readonly items = computed(() => (this.cashes.hasValue() ? this.cashes.value() : []));

  protected openCreate(): void {
    this.dialog
      .open(CashFormDialog, { width: '480px' })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.cashes.reload());
  }

  protected openEdit(cash: CashDto): void {
    this.dialog
      .open(CashFormDialog, { data: cash, width: '480px' })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.cashes.reload());
  }

  protected openAssign(cash: CashDto): void {
    this.dialog
      .open(AssignCashierDialog, { data: cash, width: '480px' })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.cashes.reload());
  }

  protected removeCashier(cash: CashDto, user: UserSummaryDto): void {
    confirmAction(this.dialog, {
      title: 'Quitar cajero',
      message: `¿Quitar a ${user.fullName} de ${cash.description}?`,
      confirmText: 'Quitar',
    })
      .pipe(
        filter(Boolean),
        switchMap(() => this.cashesApi.removeUser(cash.id, user.id)),
      )
      .subscribe(() => {
        this.notifier.success('Cajero quitado de la caja.');
        this.cashes.reload();
      });
  }

  protected remove(cash: CashDto): void {
    confirmAction(this.dialog, {
      title: 'Eliminar caja',
      message: `¿Eliminar ${cash.description}? Esta acción no se puede deshacer.`,
      confirmText: 'Eliminar',
      danger: true,
    })
      .pipe(
        filter(Boolean),
        switchMap(() => this.cashesApi.delete(cash.id)),
      )
      .subscribe(() => {
        this.notifier.success('Caja eliminada.');
        this.cashes.reload();
      });
  }
}
