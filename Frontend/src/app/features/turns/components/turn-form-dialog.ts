import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { Observable, finalize } from 'rxjs';
import { Notifier } from '../../../core/ui/notifier';
import { CashDto } from '../../../shared/data-access/cash.model';
import { CatalogsApi } from '../../../shared/data-access/catalogs-api';
import { TurnDto } from '../../../shared/data-access/turn.model';
import { controlError } from '../../../shared/validators/app-validators';
import { TurnsApi } from '../turns-api';

export interface TurnFormDialogData {
  cashes: CashDto[];
  /** Turno a reasignar. Sin turno, el diálogo crea uno nuevo. */
  turn?: TurnDto;
}

/** Crea un turno (caja + tipo de atención) o reasigna un turno pendiente a otra caja. */
@Component({
  selector: 'app-turn-form-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatSelectModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ data.turn ? 'Reasignar turno ' + data.turn.code : 'Nuevo turno' }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content class="content">
        <mat-form-field>
          <mat-label>Caja</mat-label>
          <mat-select formControlName="cashId">
            @for (cash of activeCashes(); track cash.id) {
              <mat-option [value]="cash.id">{{ cash.description }}</mat-option>
            } @empty {
              <mat-option disabled>No hay cajas activas</mat-option>
            }
          </mat-select>
          <mat-error>{{ errorOf(form.controls.cashId) }}</mat-error>
        </mat-form-field>
        @if (!data.turn) {
          <mat-form-field>
            <mat-label>Tipo de atención</mat-label>
            <mat-select formControlName="attentionTypeCode">
              @for (type of attentionTypes(); track type.code) {
                <mat-option [value]="type.code">{{ type.code }} · {{ type.description }}</mat-option>
              }
            </mat-select>
            <mat-hint>El código del turno se genera según el tipo (p. ej. AC0001).</mat-hint>
            <mat-error>{{ errorOf(form.controls.attentionTypeCode) }}</mat-error>
          </mat-form-field>
        }
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancelar</button>
        <button matButton="filled" type="submit" [disabled]="saving()">
          {{ saving() ? 'Guardando…' : data.turn ? 'Reasignar' : 'Crear turno' }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .content {
      display: flex;
      flex-direction: column;
      gap: 8px;
      min-width: min(420px, 80vw);
      padding-top: 8px;
    }
  `,
})
export class TurnFormDialog {
  protected readonly data = inject<TurnFormDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<TurnFormDialog, TurnDto>>(MatDialogRef);
  private readonly turnsApi = inject(TurnsApi);
  private readonly notifier = inject(Notifier);

  protected readonly errorOf = controlError;
  protected readonly saving = signal(false);
  protected readonly attentionTypes = toSignal(inject(CatalogsApi).attentionTypes(), { initialValue: [] });
  protected readonly activeCashes = computed(() => this.data.cashes.filter((cash) => cash.isActive));

  protected readonly form = inject(NonNullableFormBuilder).group({
    cashId: [this.data.turn?.cash.id ?? 0, [Validators.required, Validators.min(1)]],
    attentionTypeCode: ['', this.data.turn ? [] : [Validators.required]],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { cashId, attentionTypeCode } = this.form.getRawValue();
    const turn = this.data.turn;
    const request$: Observable<TurnDto> = turn
      ? this.turnsApi.reassign(turn.id, cashId)
      : this.turnsApi.create({ cashId, attentionTypeCode });

    this.saving.set(true);
    request$.pipe(finalize(() => this.saving.set(false))).subscribe((saved) => {
      this.notifier.success(
        turn
          ? `Turno ${saved.code} reasignado a ${saved.cash.description}.`
          : `Turno ${saved.code} asignado a ${saved.cash.description}.`,
      );
      this.dialogRef.close(saved);
    });
  }
}
