import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { finalize } from 'rxjs';
import { Notifier } from '../../../core/ui/notifier';
import { CashDto } from '../../../shared/data-access/cash.model';
import { CashesApi } from '../../../shared/data-access/cashes-api';
import { CashiersLookupApi } from '../../../shared/data-access/cashiers-lookup-api';

/** Asignación de un cajero activo a una caja (máximo 2 por caja; la API valida la regla). */
@Component({
  selector: 'app-assign-cashier-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatSelectModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>Asignar cajero a {{ cash.description }}</h2>
    <mat-dialog-content class="content">
      <p class="muted">Cajeros asignados: {{ cash.assignedUsers.length }} de 2.</p>
      <mat-form-field>
        <mat-label>Cajero</mat-label>
        <mat-select [formControl]="userId">
          @for (user of available(); track user.id) {
            <mat-option [value]="user.id">{{ user.fullName }} ({{ user.username }})</mat-option>
          } @empty {
            <mat-option disabled>No hay cajeros activos disponibles</mat-option>
          }
        </mat-select>
        <mat-error>Selecciona un cajero.</mat-error>
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton type="button" mat-dialog-close>Cancelar</button>
      <button matButton="filled" type="button" (click)="assign()" [disabled]="saving()">
        {{ saving() ? 'Asignando…' : 'Asignar' }}
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .content {
      min-width: min(420px, 80vw);
    }
    mat-form-field {
      width: 100%;
    }
  `,
})
export class AssignCashierDialog {
  protected readonly cash = inject<CashDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AssignCashierDialog, CashDto>>(MatDialogRef);
  private readonly cashesApi = inject(CashesApi);
  private readonly notifier = inject(Notifier);

  private readonly cashiers = toSignal(inject(CashiersLookupApi).activeCashiers(), { initialValue: [] });
  protected readonly available = computed(() => {
    const assigned = new Set(this.cash.assignedUsers.map((user) => user.id));
    return this.cashiers().filter((user) => !assigned.has(user.id));
  });

  protected readonly saving = signal(false);
  protected readonly userId = new FormControl<number | null>(null, { validators: [Validators.required] });

  protected assign(): void {
    const userId = this.userId.value;
    if (userId === null) {
      this.userId.markAsTouched();
      return;
    }
    this.saving.set(true);
    this.cashesApi
      .assignUser(this.cash.id, userId)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((updated) => {
        this.notifier.success('Cajero asignado correctamente.');
        this.dialogRef.close(updated);
      });
  }
}
