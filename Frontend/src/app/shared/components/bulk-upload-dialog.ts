import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatTableModule } from '@angular/material/table';
import { Observable, finalize } from 'rxjs';
import { BulkUploadResult } from '../../core/models/api.model';

export interface BulkUploadDialogData {
  title: string;
  /** Columnas que debe tener el archivo, en el orden sugerido. */
  columns: string[];
  upload: (file: File) => Observable<BulkUploadResult>;
}

const ALLOWED_EXTENSIONS = ['.xlsx', '.csv'];
const MAX_SIZE_BYTES = 2 * 1024 * 1024;

/** Carga masiva desde un archivo .xlsx o .csv y resumen del resultado por fila. */
@Component({
  selector: 'app-bulk-upload-dialog',
  imports: [MatDialogModule, MatButtonModule, MatTableModule],
  template: `
    <h2 mat-dialog-title>{{ data.title }}</h2>
    <mat-dialog-content>
      <p class="muted">
        Selecciona un archivo <strong>.xlsx</strong> o <strong>.csv</strong> (máximo 2 MB) con los encabezados:
      </p>
      <p class="columns">
        @for (column of data.columns; track column) {
          <code>{{ column }}</code>
        }
      </p>

      <div class="picker">
        <input #fileInput type="file" accept=".xlsx,.csv" hidden (change)="onFileSelected(fileInput.files)" />
        <button matButton="outlined" type="button" (click)="fileInput.click()" [disabled]="uploading()">
          <span class="material-symbols-outlined" aria-hidden="true">upload_file</span>
          Elegir archivo
        </button>
        <span class="file-name" aria-live="polite">{{ file()?.name ?? 'Ningún archivo seleccionado' }}</span>
      </div>
      @if (fileError()) {
        <p class="error" role="alert">{{ fileError() }}</p>
      }

      @if (result(); as summary) {
        <section class="summary" aria-live="polite">
          <div><strong>{{ summary.totalRows }}</strong><span>filas</span></div>
          <div class="ok"><strong>{{ summary.created }}</strong><span>creadas</span></div>
          <div class="bad"><strong>{{ summary.failed }}</strong><span>con error</span></div>
        </section>
        @if (summary.errors.length > 0) {
          <table mat-table [dataSource]="summary.errors" class="errors">
            <caption class="muted">Filas con error</caption>
            <ng-container matColumnDef="row">
              <th mat-header-cell *matHeaderCellDef>Fila</th>
              <td mat-cell *matCellDef="let error">{{ error.row }}</td>
            </ng-container>
            <ng-container matColumnDef="message">
              <th mat-header-cell *matHeaderCellDef>Motivo</th>
              <td mat-cell *matCellDef="let error">{{ error.message }}</td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="errorColumns"></tr>
            <tr mat-row *matRowDef="let row; columns: errorColumns"></tr>
          </table>
        }
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton type="button" (click)="close()">{{ result() ? 'Cerrar' : 'Cancelar' }}</button>
      <button matButton="filled" type="button" (click)="upload()" [disabled]="!file() || uploading()">
        {{ uploading() ? 'Cargando…' : 'Cargar' }}
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .columns {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
    }
    code {
      padding: 2px 6px;
      border-radius: 6px;
      background: var(--mat-sys-surface-container-high);
      font-size: 12px;
    }
    .picker {
      display: flex;
      align-items: center;
      gap: 12px;
      margin: 12px 0;
    }
    .file-name {
      overflow: hidden;
      text-overflow: ellipsis;
    }
    .error {
      color: var(--mat-sys-error);
    }
    .summary {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 8px;
      margin: 12px 0;
      div {
        display: flex;
        flex-direction: column;
        align-items: center;
        padding: 8px;
        border-radius: 8px;
        background: var(--mat-sys-surface-container);
      }
      strong {
        font-size: 22px;
      }
      .ok strong {
        color: var(--app-success);
      }
      .bad strong {
        color: var(--app-error);
      }
    }
    .errors {
      width: 100%;
    }
    caption {
      text-align: left;
      padding: 4px 0;
    }
  `,
})
export class BulkUploadDialog {
  protected readonly data = inject<BulkUploadDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<BulkUploadDialog, BulkUploadResult | undefined>>(MatDialogRef);

  protected readonly errorColumns = ['row', 'message'];
  protected readonly file = signal<File | null>(null);
  protected readonly fileError = signal('');
  protected readonly uploading = signal(false);
  protected readonly result = signal<BulkUploadResult | null>(null);

  protected onFileSelected(files: FileList | null): void {
    const selected = files?.item(0) ?? null;
    this.result.set(null);
    this.file.set(null);
    this.fileError.set('');
    if (!selected) {
      return;
    }
    const name = selected.name.toLowerCase();
    if (!ALLOWED_EXTENSIONS.some((extension) => name.endsWith(extension))) {
      this.fileError.set('El archivo debe ser .xlsx o .csv.');
      return;
    }
    if (selected.size > MAX_SIZE_BYTES) {
      this.fileError.set('El archivo supera el tamaño máximo de 2 MB.');
      return;
    }
    this.file.set(selected);
  }

  protected upload(): void {
    const file = this.file();
    if (!file) {
      return;
    }
    this.uploading.set(true);
    this.data
      .upload(file)
      .pipe(finalize(() => this.uploading.set(false)))
      .subscribe((result) => this.result.set(result));
  }

  protected close(): void {
    this.dialogRef.close(this.result() ?? undefined);
  }
}
