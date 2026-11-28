import { Service, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

/** Mensajes de éxito, información y error para el usuario. */
@Service()
export class Notifier {
  private readonly snackBar = inject(MatSnackBar);

  success(message: string): void {
    this.open(message, 'snack-success', 4000);
  }

  info(message: string): void {
    this.open(message, 'snack-info', 5000);
  }

  error(message: string): void {
    this.open(message, 'snack-error', 8000);
  }

  private open(message: string, panelClass: string, duration: number): void {
    this.snackBar.open(message, 'Cerrar', {
      duration,
      panelClass,
      horizontalPosition: 'end',
      verticalPosition: 'top',
      politeness: panelClass === 'snack-error' ? 'assertive' : 'polite',
    });
  }
}
