import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApi } from '../../../core/auth/auth-api';
import { controlError } from '../../../shared/validators/app-validators';
import { AuthCard } from '../components/auth-card';

/** Solicitud de recuperación de contraseña. La respuesta es la misma exista o no el correo. */
@Component({
  selector: 'app-forgot-password',
  imports: [ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatButtonModule, AuthCard],
  template: `
    <app-auth-card
      title="Recuperar contraseña"
      subtitle="Te enviaremos un enlace para restablecerla al correo registrado."
    >
      @if (sent()) {
        <div class="sent" role="status">
          <span class="material-symbols-outlined" aria-hidden="true">mark_email_read</span>
          <p>
            Si el correo está registrado, recibirás un enlace para restablecer tu contraseña. El enlace vence en
            30 minutos.
          </p>
        </div>
        <a matButton="filled" routerLink="/auth/login" class="full">Volver a iniciar sesión</a>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" novalidate class="form">
          <mat-form-field>
            <mat-label>Correo electrónico</mat-label>
            <input matInput type="email" formControlName="email" autocomplete="email" maxlength="120" required />
            <mat-error>{{ errorOf(form.controls.email) }}</mat-error>
          </mat-form-field>
          <button matButton="filled" type="submit" class="full" [disabled]="submitting()">
            {{ submitting() ? 'Enviando…' : 'Enviar enlace' }}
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
      gap: 4px;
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
    .sent {
      display: flex;
      gap: 12px;
      align-items: flex-start;
      padding: 12px;
      margin-bottom: 16px;
      border-radius: 8px;
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
      p {
        margin: 0;
      }
    }
  `,
})
export class ForgotPassword {
  private readonly authApi = inject(AuthApi);

  protected readonly errorOf = controlError;
  protected readonly submitting = signal(false);
  protected readonly sent = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(120)]],
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.authApi
      .forgotPassword({ email: this.form.getRawValue().email.trim() })
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe(() => this.sent.set(true));
  }
}
