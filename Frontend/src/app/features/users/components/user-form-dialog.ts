import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable, finalize } from 'rxjs';
import { RoleCode } from '../../../core/models/api.model';
import { UserDto } from '../../../core/models/user.model';
import { Notifier } from '../../../core/ui/notifier';
import { CatalogsApi } from '../../../shared/data-access/catalogs-api';
import { AppValidators, controlError } from '../../../shared/validators/app-validators';
import { UsersApi } from '../users-api';

export interface UserFormDialogData {
  user?: UserDto;
  /** Rol de quien crea: un gestor crea usuarios que quedan pendientes de aprobación. */
  creatorRole: RoleCode;
}

const ASSIGNABLE_ROLES: readonly RoleCode[] = ['GESTOR', 'CAJERO'];

/** Alta y edición de gestores y cajeros. */
@Component({
  selector: 'app-user-form-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ isEdit ? 'Editar usuario' : 'Nuevo usuario' }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content>
        @if (!isEdit && data.creatorRole === 'GESTOR') {
          <p class="notice" role="note">
            El usuario quedará <strong>pendiente de aprobación</strong> hasta que un administrador lo apruebe.
          </p>
        }
        <div class="form-grid">
          @if (!isEdit) {
            <mat-form-field>
              <mat-label>Usuario</mat-label>
              <input matInput formControlName="username" autocomplete="off" maxlength="20" />
              <mat-hint>8 a 20 letras y números, con al menos un número.</mat-hint>
              <mat-error>{{ errorOf(form.controls.username) }}</mat-error>
            </mat-form-field>
            <mat-form-field>
              <mat-label>Contraseña</mat-label>
              <input matInput type="password" formControlName="password" autocomplete="new-password" maxlength="30" />
              <mat-hint>8 a 30 caracteres, una mayúscula y un número.</mat-hint>
              <mat-error>{{ errorOf(form.controls.password) }}</mat-error>
            </mat-form-field>
          } @else {
            <mat-form-field class="full">
              <mat-label>Usuario</mat-label>
              <input matInput [value]="data.user?.username ?? ''" disabled />
              <mat-hint>El nombre de usuario no se puede modificar.</mat-hint>
            </mat-form-field>
          }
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
            <mat-label>Correo</mat-label>
            <input matInput type="email" formControlName="email" autocomplete="email" maxlength="100" />
            <mat-error>{{ errorOf(form.controls.email) }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Identificación</mat-label>
            <input matInput formControlName="identification" inputmode="numeric" maxlength="13" />
            <mat-error>{{ errorOf(form.controls.identification) }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Rol</mat-label>
            <mat-select formControlName="roleId">
              @for (role of roles(); track role.id) {
                <mat-option [value]="role.id">{{ role.name }}</mat-option>
              }
            </mat-select>
            <mat-error>{{ errorOf(form.controls.roleId) }}</mat-error>
          </mat-form-field>
        </div>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancelar</button>
        <button matButton="filled" type="submit" [disabled]="saving()">{{ saving() ? 'Guardando…' : 'Guardar' }}</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .form-grid {
      min-width: min(640px, 80vw);
      padding-top: 8px;
    }
    .notice {
      margin: 0 0 12px;
      padding: 10px 12px;
      border-radius: 8px;
      background: #fff0c7;
      color: #6b4500;
    }
  `,
})
export class UserFormDialog {
  protected readonly data = inject<UserFormDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<UserFormDialog, UserDto>>(MatDialogRef);
  private readonly usersApi = inject(UsersApi);
  private readonly notifier = inject(Notifier);

  protected readonly errorOf = controlError;
  protected readonly isEdit = !!this.data.user;
  protected readonly saving = signal(false);

  private readonly allRoles = toSignal(inject(CatalogsApi).roles(), { initialValue: [] });
  protected readonly roles = computed(() => this.allRoles().filter((role) => ASSIGNABLE_ROLES.includes(role.code)));

  protected readonly form = inject(NonNullableFormBuilder).group({
    username: [this.data.user?.username ?? '', this.isEdit ? [] : [Validators.required, AppValidators.username]],
    password: ['', this.isEdit ? [] : [Validators.required, AppValidators.password]],
    firstName: [this.data.user?.firstName ?? '', [Validators.required, Validators.maxLength(50)]],
    lastName: [this.data.user?.lastName ?? '', [Validators.required, Validators.maxLength(50)]],
    email: [this.data.user?.email ?? '', [Validators.required, Validators.email, Validators.maxLength(100)]],
    identification: [this.data.user?.identification ?? '', [Validators.required, AppValidators.identification]],
    roleId: [this.data.user?.role.id ?? 0, [Validators.required, Validators.min(1)]],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const details = {
      firstName: value.firstName.trim(),
      lastName: value.lastName.trim(),
      email: value.email.trim(),
      identification: value.identification.trim(),
      roleId: value.roleId,
    };
    const user = this.data.user;
    const request$: Observable<UserDto> = user
      ? this.usersApi.update(user.id, details)
      : this.usersApi.create({ ...details, username: value.username.trim(), password: value.password });

    this.saving.set(true);
    request$.pipe(finalize(() => this.saving.set(false))).subscribe((saved) => {
      const message = user
        ? 'Usuario actualizado correctamente.'
        : saved.status.code === 'PEN'
          ? 'Usuario creado. Queda pendiente de aprobación por un administrador.'
          : 'Usuario creado correctamente.';
      this.notifier.success(message);
      this.dialogRef.close(saved);
    });
  }
}
