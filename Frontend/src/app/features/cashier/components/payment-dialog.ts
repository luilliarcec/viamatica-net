import { CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { finalize } from 'rxjs';
import { Notifier } from '../../../core/ui/notifier';
import { CatalogsApi } from '../../../shared/data-access/catalogs-api';
import { controlError } from '../../../shared/validators/app-validators';
import { CashierApi } from '../cashier-api';
import { ContractDto, PaymentDto } from '../cashier.model';

/** Registro de un pago sobre un contrato activo. */
@Component({
  selector: 'app-payment-dialog',
  imports: [CurrencyPipe, ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>Registrar pago</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content class="content">
        <p class="muted">
          {{ contract.service.name }} · mensualidad {{ contract.service.price | currency: 'USD' }} · contrato #{{ contract.id }}
        </p>
        <mat-form-field>
          <mat-label>Monto (USD)</mat-label>
          <input matInput type="number" formControlName="amount" min="0.01" step="0.01" />
          <mat-error>{{ errorOf(form.controls.amount) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Forma de pago</mat-label>
          <mat-select formControlName="paymentMethodId">
            @for (method of paymentMethods(); track method.id) {
              <mat-option [value]="method.id">{{ method.description }}</mat-option>
            }
          </mat-select>
          <mat-error>{{ errorOf(form.controls.paymentMethodId) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Referencia (opcional)</mat-label>
          <input matInput formControlName="reference" maxlength="50" />
          <mat-error>{{ errorOf(form.controls.reference) }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancelar</button>
        <button matButton="filled" type="submit" [disabled]="saving()">{{ saving() ? 'Registrando…' : 'Registrar pago' }}</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .content {
      display: flex;
      flex-direction: column;
      gap: 8px;
      min-width: min(440px, 80vw);
    }
  `,
})
export class PaymentDialog {
  protected readonly contract = inject<ContractDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<PaymentDialog, PaymentDto>>(MatDialogRef);
  private readonly cashierApi = inject(CashierApi);
  private readonly notifier = inject(Notifier);

  protected readonly errorOf = controlError;
  protected readonly saving = signal(false);
  protected readonly paymentMethods = toSignal(inject(CatalogsApi).paymentMethods(), { initialValue: [] });

  protected readonly form = inject(NonNullableFormBuilder).group({
    amount: [this.contract.service.price, [Validators.required, Validators.min(0.01)]],
    paymentMethodId: [this.contract.paymentMethod.id, [Validators.required, Validators.min(1)]],
    reference: ['', [Validators.maxLength(50)]],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { amount, paymentMethodId, reference } = this.form.getRawValue();
    this.saving.set(true);
    this.cashierApi
      .createPayment({
        contractId: this.contract.id,
        amount: Math.round(amount * 100) / 100,
        paymentMethodId,
        reference: reference.trim() || undefined,
      })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((payment) => {
        this.notifier.success('Pago registrado correctamente.');
        this.dialogRef.close(payment);
      });
  }
}
