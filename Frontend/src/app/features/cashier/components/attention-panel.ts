import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, input, output } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatMenuModule } from '@angular/material/menu';
import { MatTableModule } from '@angular/material/table';
import { filter, switchMap } from 'rxjs';
import { EMPTY_PAGE } from '../../../core/models/api.model';
import { Notifier } from '../../../core/ui/notifier';
import { confirmAction } from '../../../shared/components/confirm-dialog';
import { StatusChip } from '../../../shared/components/status-chip';
import { CashierApi } from '../cashier-api';
import { ACTIVE_CONTRACT_STATUSES, AttentionDto, ContractDto } from '../cashier.model';
import { ContractDialog, ContractDialogData } from './contract-dialog';
import { FinishAttentionDialog } from './finish-attention-dialog';
import { PaymentDialog } from './payment-dialog';

/**
 * Atención en curso: datos del cliente, sus contratos y pagos, y los procesos de caja
 * (contratar, pagar, cambiar servicio, cambiar forma de pago y cancelar contrato).
 */
@Component({
  selector: 'app-attention-panel',
  imports: [CurrencyPipe, DatePipe, MatButtonModule, MatMenuModule, MatTableModule, StatusChip],
  templateUrl: './attention-panel.html',
  styleUrl: './attention-panel.scss',
})
export class AttentionPanel {
  private readonly cashierApi = inject(CashierApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);

  readonly attention = input.required<AttentionDto>();
  readonly finished = output<AttentionDto>();

  private readonly clientId = computed(() => this.attention().client.id);

  protected readonly contracts = rxResource({
    params: () => this.clientId(),
    stream: ({ params }) => this.cashierApi.contracts(params),
    defaultValue: EMPTY_PAGE,
  });
  protected readonly contractList = computed(() => (this.contracts.hasValue() ? this.contracts.value().items : []));

  protected readonly payments = rxResource({
    params: () => this.clientId(),
    stream: ({ params }) => this.cashierApi.payments(params),
    defaultValue: EMPTY_PAGE,
  });
  protected readonly paymentList = computed(() => (this.payments.hasValue() ? this.payments.value().items : []));

  protected readonly contractColumns = ['id', 'service', 'paymentMethod', 'status', 'period', 'actions'];
  protected readonly paymentColumns = ['paymentDate', 'serviceName', 'amount', 'paymentMethod', 'reference'];

  protected isActive(contract: ContractDto): boolean {
    return ACTIVE_CONTRACT_STATUSES.includes(contract.status.code);
  }

  protected newContract(): void {
    const attention = this.attention();
    this.openContractDialog({ mode: 'create', clientId: attention.client.id, clientName: attention.client.fullName });
  }

  protected changeService(contract: ContractDto): void {
    this.openContractDialog({ mode: 'change-service', contract });
  }

  protected changePaymentMethod(contract: ContractDto): void {
    this.openContractDialog({ mode: 'change-payment', contract });
  }

  protected registerPayment(contract: ContractDto): void {
    this.dialog
      .open(PaymentDialog, { data: contract, width: '480px' })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.payments.reload());
  }

  protected cancelContract(contract: ContractDto): void {
    confirmAction(this.dialog, {
      title: 'Cancelar contrato',
      message: `¿Cancelar el contrato #${contract.id} de ${contract.service.name}? La fecha de fin será hoy.`,
      confirmText: 'Cancelar contrato',
      danger: true,
    })
      .pipe(
        filter(Boolean),
        switchMap(() => this.cashierApi.cancelContract(contract.id)),
      )
      .subscribe(() => {
        this.notifier.success(`Contrato #${contract.id} cancelado.`);
        this.contracts.reload();
      });
  }

  protected finish(): void {
    this.dialog
      .open(FinishAttentionDialog, { data: this.attention(), width: '480px' })
      .afterClosed()
      .pipe(filter((result): result is AttentionDto => !!result))
      .subscribe((result) => this.finished.emit(result));
  }

  private openContractDialog(data: ContractDialogData): void {
    this.dialog
      .open(ContractDialog, { data, width: '560px' })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.contracts.reload());
  }
}
