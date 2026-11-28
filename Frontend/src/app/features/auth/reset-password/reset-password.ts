import { Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApi } from '../../../core/auth/auth-api';
import { LOGIN_URL } from '../../../core/auth/auth-guards';
import { Notifier } from '../../../core/ui/notifier';
import { AppValidators, controlError } from '../../../shared/validators/app-validators';
import { AuthCard } from '../components/auth-card';

/** Restablecimiento de contraseña desde el enlace recibido por correo (`?token=`). */
@Component({
  selector: 'app-reset-password',
  imports: [ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatButtonModule, AuthCard],
  template: `
    <app-auth-card title="Restablecer contraseña" subtitle="Elige una nueva contraseña para tu cuenta.">
      @if (!token()) {
        <p class="invalid" role="alert">
          El enlace no es válido. Solicita uno nuevo desde "¿Olvidaste tu contraseña?".
        </p>
        <a matButton="filled" routerLink="/auth/forgot-password" class="full">Solicitar un nuevo enlace</a>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" novalidate class="form">
          <mat-form-field>
            <mat-label>Nueva contraseña</mat-label>
            <input matInput type="password" formControlName="newPassword" autocomplete="new-password" maxlength="30" />
            <mat-hint>8 a 30 caracteres, con al menos una mayúscula y un número.</mat-hint>
            <mat-error>{{ errorOf(form.controls.newPassword) }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Confirmar contraseña</mat-label>
            <input matInput type="password" formControlName="confirmPassword" autocomplete="new-password" maxlength="30" />
            <mat-error>{{ errorOf(form.controls.confirmPassword) }}</mat-error>
          </mat-form-field>
          @if (form.hasError('mismatch') && form.controls.confirmPassword.touched) {
            <p class="invalid" role="alert">{{ errorOf(form) }}</p>
          }
          <button matButton="filled" type="submit" class="full" [disabled]="submitting()">
            {{ submitting() ? 'Guardando…' : 'Restablecer contraseña' }}
          </button>
          <a class="link" routerLink="/auth/login">Volver a iniciar sesión</a>
        </form>
      }
    </app-auth-card>
  `,
  styles: `
    .form {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }
    .full {
      width: 100%;
      height: 44px;
    }
    .link {
      margin-top: 16px;
      align-self: center;
      color: var(--mat-sys-primary);
    }
    .invalid {
      margin: 0 0 12px;
      color: var(--mat-sys-error);
    }
  `,
})
export class ResetPassword {
  private readonly authApi = inject(AuthApi);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);

  /** Token del enlace, enlazado desde el query param `token`. */
  readonly token = input<string>('');

  protected readonly errorOf = controlError;
  protected readonly submitting = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      newPassword: ['', [Validators.required, AppValidators.password]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: [AppValidators.matchFields('newPassword', 'confirmPassword')] },
  );

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.authApi
      .resetPassword({ token: this.token(), newPassword: this.form.getRawValue().newPassword })
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe(() => {
        this.notifier.success('Tu contraseña se restableció. Ya puedes iniciar sesión.');
        void this.router.navigateByUrl(LOGIN_URL);
      });
  }
}
