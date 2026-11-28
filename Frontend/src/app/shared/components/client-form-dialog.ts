import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Observable, finalize } from 'rxjs';
import { Notifier } from '../../core/ui/notifier';
import { ClientDto } from '../data-access/client.model';
import { ClientsApi } from '../data-access/clients-api';
import { AppValidators, controlError } from '../validators/app-validators';

export interface ClientFormDialogData {
  /** Cliente a editar. Sin cliente, el diálogo registra uno nuevo. */
  client?: ClientDto;
  /** Identificación sugerida al registrar (p. ej. la buscada por el cajero). */
  identification?: string;
}

/** Registro y edición de clientes con las mismas reglas de validación de la API. */
@Component({
  selector: 'app-client-form-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ isEdit ? 'Editar cliente' : 'Registrar cliente' }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content class="form-grid">
        <mat-form-field>
          <mat-label>Nombres</mat-label>
          <input matInput formControlName="firstName" autocomplete="given-name" maxlength="50" />
          <mat-error>{{ errorOf(form.controls.firstName) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Apellidos</mat-label>
          <input matInput formControlName="lastName" autocomplete="family-name" maxlength="50" />
          <mat-error>{{ errorOf(form.controls.lastName) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Identificación</mat-label>
          <input matInput formControlName="identification" inputmode="numeric" maxlength="13" />
          @if (isEdit) {
            <mat-hint>La identificación no se puede modificar.</mat-hint>
          }
          <mat-error>{{ errorOf(form.controls.identification) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Correo</mat-label>
          <input matInput type="email" formControlName="email" autocomplete="email" maxlength="120" />
          <mat-error>{{ errorOf(form.controls.email) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Teléfono</mat-label>
          <input matInput formControlName="phoneNumber" inputmode="numeric" maxlength="10" placeholder="09XXXXXXXX" />
          <mat-error>{{ errorOf(form.controls.phoneNumber) }}</mat-error>
        </mat-form-field>
        <mat-form-field class="full">
          <mat-label>Dirección</mat-label>
          <input matInput formControlName="address" autocomplete="street-address" maxlength="100" />
          <mat-hint align="end">{{ form.controls.address.value.length }}/100</mat-hint>
          <mat-error>{{ errorOf(form.controls.address) }}</mat-error>
        </mat-form-field>
        <mat-form-field class="full">
          <mat-label>Referencia de la dirección</mat-label>
          <input matInput formControlName="referenceAddress" maxlength="100" />
          <mat-hint align="end">{{ form.controls.referenceAddress.value.length }}/100</mat-hint>
          <mat-error>{{ errorOf(form.controls.referenceAddress) }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancelar</button>
        <button matButton="filled" type="submit" [disabled]="saving()">
          {{ saving() ? 'Guardando…' : 'Guardar' }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .form-grid {
      min-width: min(640px, 80vw);
      padding-top: 8px;
    }
  `,
})
export class ClientFormDialog {
  private readonly data = inject<ClientFormDialogData | null>(MAT_DIALOG_DATA, { optional: true });
  private readonly dialogRef = inject<MatDialogRef<ClientFormDialog, ClientDto>>(MatDialogRef);
  private readonly clientsApi = inject(ClientsApi);
  private readonly notifier = inject(Notifier);

  protected readonly errorOf = controlError;
  protected readonly saving = signal(false);
  protected readonly isEdit = !!this.data?.client;

  protected readonly form = inject(NonNullableFormBuilder).group({
    firstName: [this.data?.client?.firstName ?? '', [Validators.required, Validators.maxLength(50)]],
    lastName: [this.data?.client?.lastName ?? '', [Validators.required, Validators.maxLength(50)]],
    identification: [
      { value: this.data?.client?.identification ?? this.data?.identification ?? '', disabled: this.isEdit },
      [Validators.required, AppValidators.identification],
    ],
    email: [this.data?.client?.email ?? '', [Validators.required, Validators.email, Validators.maxLength(120)]],
    phoneNumber: [this.data?.client?.phoneNumber ?? '', [Validators.required, AppValidators.phone]],
    address: [this.data?.client?.address ?? '', [Validators.required, AppValidators.lengthBetween(20, 100)]],
    referenceAddress: [
      this.data?.client?.referenceAddress ?? '',
      [Validators.required, AppValidators.lengthBetween(20, 100)],
    ],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const payload = {
      firstName: value.firstName.trim(),
      lastName: value.lastName.trim(),
      email: value.email.trim(),
      phoneNumber: value.phoneNumber.trim(),
      address: value.address.trim(),
      referenceAddress: value.referenceAddress.trim(),
    };
    const client = this.data?.client;
    const request$: Observable<ClientDto> = client
      ? this.clientsApi.update(client.id, payload)
      : this.clientsApi.create({ ...payload, identification: value.identification.trim() });

    this.saving.set(true);
    request$.pipe(finalize(() => this.saving.set(false))).subscribe((saved) => {
      this.notifier.success(client ? 'Cliente actualizado correctamente.' : 'Cliente registrado correctamente.');
      this.dialogRef.close(saved);
    });
  }
}
