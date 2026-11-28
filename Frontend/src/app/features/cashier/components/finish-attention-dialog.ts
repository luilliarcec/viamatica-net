import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { finalize } from 'rxjs';
import { Notifier } from '../../../core/ui/notifier';
import { controlError } from '../../../shared/validators/app-validators';
import { CashierApi } from '../cashier-api';
import { AttentionDto } from '../cashier.model';

/** Cierra la atención en curso como atendida o cancelada, con observaciones opcionales. */
@Component({
  selector: 'app-finish-attention-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatRadioModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>Finalizar atención {{ attention.turn.code }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content class="content">
        <p class="muted">Cliente: {{ attention.client.fullName }}</p>
        <mat-radio-group formControlName="attended" aria-label="Resultado de la atención" class="options">
          <mat-radio-button [value]="true">Atendida</mat-radio-button>
          <mat-radio-button [value]="false">Cancelada</mat-radio-button>
        </mat-radio-group>
        <mat-form-field>
          <mat-label>Observaciones</mat-label>
          <textarea matInput formControlName="notes" rows="3" maxlength="250"></textarea>
          <mat-hint align="end">{{ form.controls.notes.value.length }}/250</mat-hint>
          <mat-error>{{ errorOf(form.controls.notes) }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Volver</button>
        <button matButton="filled" type="submit" [disabled]="saving()">{{ saving() ? 'Guardando…' : 'Finalizar' }}</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .content {
      display: flex;
      flex-direction: column;
      gap: 12px;
      min-width: min(440px, 80vw);
    }
    .options {
      display: flex;
      gap: 16px;
    }
  `,
})
export class FinishAttentionDialog {
  protected readonly attention = inject<AttentionDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<FinishAttentionDialog, AttentionDto>>(MatDialogRef);
  private readonly cashierApi = inject(CashierApi);
  private readonly notifier = inject(Notifier);

  protected readonly errorOf = controlError;
  protected readonly saving = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    attended: [true],
    notes: ['', [Validators.maxLength(250)]],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { attended, notes } = this.form.getRawValue();
    this.saving.set(true);
    this.cashierApi
      .finishAttention(this.attention.id, { attended, notes: notes.trim() || undefined })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((finished) => {
        this.notifier.success(attended ? `Turno ${finished.turn.code} atendido.` : `Turno ${finished.turn.code} cancelado.`);
        this.dialogRef.close(finished);
      });
  }
}
