import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { Observable, finalize } from 'rxjs';
import { Notifier } from '../../../core/ui/notifier';
import { CashDto } from '../../../shared/data-access/cash.model';
import { CashesApi } from '../../../shared/data-access/cashes-api';
import { controlError } from '../../../shared/validators/app-validators';

/** Alta y edición de cajas. */
@Component({
  selector: 'app-cash-form-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatSlideToggleModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ cash ? 'Editar caja' : 'Nueva caja' }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content class="content">
        <mat-form-field>
          <mat-label>Descripción</mat-label>
          <input matInput formControlName="description" maxlength="50" />
          <mat-error>{{ errorOf(form.controls.description) }}</mat-error>
        </mat-form-field>
        @if (cash) {
          <mat-slide-toggle formControlName="isActive">Caja activa</mat-slide-toggle>
        }
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancelar</button>
        <button matButton="filled" type="submit" [disabled]="saving()">{{ saving() ? 'Guardando…' : 'Guardar' }}</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .content {
      display: flex;
      flex-direction: column;
      gap: 12px;
      min-width: min(420px, 80vw);
      padding-top: 8px;
    }
  `,
})
export class CashFormDialog {
  protected readonly cash = inject<CashDto | null>(MAT_DIALOG_DATA, { optional: true });
  private readonly dialogRef = inject<MatDialogRef<CashFormDialog, CashDto>>(MatDialogRef);
  private readonly cashesApi = inject(CashesApi);
  private readonly notifier = inject(Notifier);

  protected readonly errorOf = controlError;
  protected readonly saving = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    description: [this.cash?.description ?? '', [Validators.required, Validators.maxLength(50)]],
    isActive: [this.cash?.isActive ?? true],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { description, isActive } = this.form.getRawValue();
    const request$: Observable<CashDto> = this.cash
      ? this.cashesApi.update(this.cash.id, { description: description.trim(), isActive })
      : this.cashesApi.create({ description: description.trim() });

    this.saving.set(true);
    request$.pipe(finalize(() => this.saving.set(false))).subscribe((saved) => {
      this.notifier.success(this.cash ? 'Caja actualizada correctamente.' : 'Caja creada correctamente.');
      this.dialogRef.close(saved);
    });
  }
}
