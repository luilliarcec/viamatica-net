import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApi } from '../../../core/auth/auth-api';
import { HOME_URL } from '../../../core/auth/auth-guards';
import { describeHttpError } from '../../../core/http/problem-details';
import { Notifier } from '../../../core/ui/notifier';
import { AppValidators, controlError } from '../../../shared/validators/app-validators';
import { AuthCard } from '../components/auth-card';

/** Inicio de sesión: valida los datos en el cliente antes de llamar a la API. */
@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatButtonModule, AuthCard],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private readonly authApi = inject(AuthApi);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);

  protected readonly errorOf = controlError;
  protected readonly submitting = signal(false);
  protected readonly hidePassword = signal(true);
  protected readonly serverError = signal('');

  protected readonly form = inject(NonNullableFormBuilder).group({
    username: ['', [Validators.required, AppValidators.username]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(30)]],
  });

  protected submit(): void {
    this.serverError.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { username, password } = this.form.getRawValue();
    this.submitting.set(true);
    this.authApi
      .login({ username: username.trim(), password })
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: (response) => {
          this.notifier.success(`Bienvenido, ${response.user.firstName || response.user.username}.`);
          void this.router.navigateByUrl(HOME_URL);
        },
        error: (error: unknown) => {
          if (error instanceof HttpErrorResponse) {
            this.serverError.set(describeHttpError(error));
          }
        },
      });
  }
}
