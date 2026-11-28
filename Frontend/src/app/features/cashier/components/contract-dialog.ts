import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { Observable, finalize } from 'rxjs';
import { Notifier } from '../../../core/ui/notifier';
import { CatalogsApi } from '../../../shared/data-access/catalogs-api';
import { controlError } from '../../../shared/validators/app-validators';
import { CashierApi } from '../cashier-api';
import { ContractDto } from '../cashier.model';

export type ContractDialogData =
  | { mode: 'create'; clientId: number; clientName: string }
  | { mode: 'change-service'; contract: ContractDto }
  | { mode: 'change-payment'; contract: ContractDto };

const TITLES: Record<ContractDialogData['mode'], string> = {
  create: 'Contratar servicio',
  'change-service': 'Cambiar servicio',
  'change-payment': 'Cambiar forma de pago',
};

/** Contratación, cambio de servicio y cambio de forma de pago de un contrato. */
@Component({
  selector: 'app-contract-dialog',
  imports: [CurrencyPipe, ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatSelectModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ title }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content class="content">
        @if (currentContract; as contract) {
          <p class="current">
            Contrato actual: <strong>{{ contract.service.name }}</strong> ({{ contract.service.speedMbps }} Mbps,
            {{ contract.service.price | currency: 'USD' }}) · {{ contract.paymentMethod.description }}
          </p>
        } @else {
          <p class="muted">Cliente: <strong>{{ clientName }}</strong></p>
        }

        @if (data.mode !== 'change-payment') {
          <mat-form-field>
            <mat-label>{{ data.mode === 'create' ? 'Servicio' : 'Nuevo servicio' }}</mat-label>
            <mat-select formControlName="serviceId">
              @for (service of selectableServices(); track service.id) {
                <mat-option [value]="service.id">
                  {{ service.name }} · {{ service.speedMbps }} Mbps · {{ service.price | currency: 'USD' }}
                </mat-option>
              }
            </mat-select>
            <mat-error>{{ errorOf(form.controls.serviceId) }}</mat-error>
          </mat-form-field>
          @if (selectedService(); as service) {
            <div class="service-detail">
              <p>{{ service.description }}</p>
              @if (service.devices.length > 0) {
                <p class="muted">Equipos: {{ service.devices.join(', ') }}</p>
              }
              @if (speedChange(); as change) {
                <p class="change">{{ change }}</p>
              }
            </div>
          }
        }

        @if (data.mode !== 'change-service') {
          <mat-form-field>
            <mat-label>{{ data.mode === 'create' ? 'Forma de pago' : 'Nueva forma de pago' }}</mat-label>
            <mat-select formControlName="paymentMethodId">
              @for (method of paymentMethods(); track method.id) {
                <mat-option [value]="method.id">{{ method.description }}</mat-option>
              }
            </mat-select>
            <mat-error>{{ errorOf(form.controls.paymentMethodId) }}</mat-error>
          </mat-form-field>
        }

        @if (data.mode === 'change-service') {
          <p class="muted note">
            El contrato actual pasará a <strong>sustituido</strong> y se creará uno nuevo en
            <strong>renovación de servicio</strong> con la misma fecha de fin.
          </p>
        }
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancelar</button>
        <button matButton="filled" type="submit" [disabled]="saving()">{{ saving() ? 'Guardando…' : 'Confirmar' }}</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .content {
      display: flex;
      flex-direction: column;
      gap: 8px;
      min-width: min(520px, 80vw);
    }
    .current {
      margin: 0 0 8px;
    }
    .service-detail p {
      margin: 0 0 4px;
    }
    .change {
      font-weight: 500;
      color: var(--mat-sys-primary);
    }
    .note {
      margin: 0;
    }
  `,
})
export class ContractDialog {
  protected readonly data = inject<ContractDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ContractDialog, ContractDto>>(MatDialogRef);
  private readonly cashierApi = inject(CashierApi);
  private readonly notifier = inject(Notifier);
  private readonly catalogs = inject(CatalogsApi);

  protected readonly errorOf = controlError;
  protected readonly title = TITLES[this.data.mode];
  protected readonly currentContract = this.data.mode === 'create' ? null : this.data.contract;
  protected readonly clientName = this.data.mode === 'create' ? this.data.clientName : this.data.contract.client.fullName;
  protected readonly saving = signal(false);

  private readonly services = toSignal(this.catalogs.services(), { initialValue: [] });
  protected readonly paymentMethods = toSignal(this.catalogs.paymentMethods(), { initialValue: [] });

  protected readonly form = inject(NonNullableFormBuilder).group({
    serviceId: [0, this.data.mode === 'change-payment' ? [] : [Validators.required, Validators.min(1)]],
    paymentMethodId: [0, this.data.mode === 'change-service' ? [] : [Validators.required, Validators.min(1)]],
  });

  private readonly serviceId = toSignal(this.form.controls.serviceId.valueChanges, { initialValue: 0 });

  protected readonly selectableServices = computed(() =>
    this.services().filter((service) => service.id !== this.currentContract?.service.id),
  );
  protected readonly selectedService = computed(() =>
    this.services().find((service) => service.id === this.serviceId()),
  );
  protected readonly speedChange = computed(() => {
    const selected = this.selectedService();
    const current = this.currentContract?.service;
    if (!selected || !current || this.data.mode !== 'change-service') {
      return '';
    }
    const diff = selected.speedMbps - current.speedMbps;
    return diff > 0 ? `Sube ${diff} Mbps de velocidad.` : diff < 0 ? `Baja ${-diff} Mbps de velocidad.` : 'Misma velocidad.';
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { serviceId, paymentMethodId } = this.form.getRawValue();
    let request$: Observable<ContractDto>;
    let message: string;
    switch (this.data.mode) {
      case 'create':
        request$ = this.cashierApi.createContract({ clientId: this.data.clientId, serviceId, paymentMethodId });
        message = 'Servicio contratado correctamente.';
        break;
      case 'change-service':
        request$ = this.cashierApi.changeService(this.data.contract.id, serviceId);
        message = 'Servicio cambiado. Se creó el contrato de renovación.';
        break;
      case 'change-payment':
        request$ = this.cashierApi.changePaymentMethod(this.data.contract.id, paymentMethodId);
        message = 'Forma de pago actualizada.';
        break;
    }

    this.saving.set(true);
    request$.pipe(finalize(() => this.saving.set(false))).subscribe((contract) => {
      this.notifier.success(message);
      this.dialogRef.close(contract);
    });
  }
}
