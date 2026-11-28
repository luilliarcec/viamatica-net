import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { filter, finalize } from 'rxjs';
import { describeHttpError } from '../../../core/http/problem-details';
import { ClientFormDialog } from '../../../shared/components/client-form-dialog';
import { StatusChip } from '../../../shared/components/status-chip';
import { ClientDto } from '../../../shared/data-access/client.model';
import { ClientsApi } from '../../../shared/data-access/clients-api';
import { TurnDto } from '../../../shared/data-access/turn.model';
import { AppValidators, controlError } from '../../../shared/validators/app-validators';

type LookupState = 'idle' | 'found' | 'not-found';

/**
 * Antes de atender, el cajero busca al cliente por identificación.
 * Si ya existe se usa ese registro; si no, se registra (una sola vez por identificación).
 */
@Component({
  selector: 'app-client-lookup-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatButtonModule, StatusChip],
  template: `
    <h2 mat-dialog-title>Atender turno {{ turn.code }}</h2>
    <mat-dialog-content class="content">
      <p class="muted">Busca al cliente por su número de identificación.</p>
      <form class="search" (ngSubmit)="search()" novalidate>
        <mat-form-field>
          <mat-label>Identificación</mat-label>
          <input matInput [formControl]="identification" inputmode="numeric" maxlength="13" cdkFocusInitial />
          <mat-error>{{ errorOf(identification) }}</mat-error>
        </mat-form-field>
        <button matButton="tonal" type="submit" [disabled]="searching()">
          {{ searching() ? 'Buscando…' : 'Buscar' }}
        </button>
      </form>

      @switch (state()) {
        @case ('found') {
          @if (client(); as found) {
            <div class="result found" role="status">
              <span class="material-symbols-outlined" aria-hidden="true">person_check</span>
              <div>
                <strong>{{ found.fullName }}</strong>
                <span class="muted">{{ found.identification }} · {{ found.email }} · {{ found.phoneNumber }}</span>
                <app-status-chip [status]="found.status" />
              </div>
            </div>
          }
        }
        @case ('not-found') {
          <div class="result missing" role="status">
            <span class="material-symbols-outlined" aria-hidden="true">person_search</span>
            <div>
              <strong>Cliente no registrado</strong>
              <span class="muted">Regístralo para continuar con la atención.</span>
            </div>
            <button matButton="filled" type="button" (click)="register()">Registrar cliente</button>
          </div>
        }
      }
      @if (lookupError()) {
        <p class="error" role="alert">{{ lookupError() }}</p>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton type="button" mat-dialog-close>Cancelar</button>
      <button matButton="filled" type="button" (click)="confirm()" [disabled]="state() !== 'found'">
        Iniciar atención
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .content {
      min-width: min(520px, 80vw);
    }
    .search {
      display: flex;
      align-items: flex-start;
      gap: 12px;
      mat-form-field {
        flex: 1;
      }
      button {
        margin-top: 8px;
      }
    }
    .result {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 12px;
      border-radius: 8px;
      div {
        flex: 1;
        display: flex;
        flex-direction: column;
        align-items: flex-start;
        gap: 2px;
      }
    }
    .found {
      background: #d7f5df;
      color: #0d5124;
    }
    .missing {
      background: var(--mat-sys-surface-container-high);
    }
    .error {
      color: var(--mat-sys-error);
    }
  `,
})
export class ClientLookupDialog {
  protected readonly turn = inject<TurnDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ClientLookupDialog, ClientDto>>(MatDialogRef);
  private readonly dialog = inject(MatDialog);
  private readonly clientsApi = inject(ClientsApi);

  protected readonly errorOf = controlError;
  protected readonly identification = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, AppValidators.identification],
  });
  protected readonly searching = signal(false);
  protected readonly state = signal<LookupState>('idle');
  protected readonly client = signal<ClientDto | null>(null);
  protected readonly lookupError = signal('');

  protected search(): void {
    this.lookupError.set('');
    if (this.identification.invalid) {
      this.identification.markAsTouched();
      return;
    }
    this.searching.set(true);
    this.clientsApi
      .findByIdentification(this.identification.value.trim())
      .pipe(finalize(() => this.searching.set(false)))
      .subscribe({
        next: (client) => {
          this.client.set(client);
          this.state.set('found');
        },
        error: (error: unknown) => {
          this.client.set(null);
          if (error instanceof HttpErrorResponse && error.status === 404) {
            this.state.set('not-found');
          } else if (error instanceof HttpErrorResponse) {
            this.state.set('idle');
            this.lookupError.set(describeHttpError(error));
          }
        },
      });
  }

  protected register(): void {
    this.dialog
      .open(ClientFormDialog, { data: { identification: this.identification.value.trim() }, width: '720px' })
      .afterClosed()
      .pipe(filter((client): client is ClientDto => !!client))
      .subscribe((client) => {
        this.client.set(client);
        this.state.set('found');
      });
  }

  protected confirm(): void {
    const client = this.client();
    if (client) {
      this.dialogRef.close(client);
    }
  }
}
