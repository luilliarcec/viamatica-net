import { DatePipe } from '@angular/common';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { debounceTime, distinctUntilChanged, filter, switchMap } from 'rxjs';
import { EMPTY_PAGE } from '../../../core/models/api.model';
import { Notifier } from '../../../core/ui/notifier';
import { BulkUploadDialog, BulkUploadDialogData } from '../../../shared/components/bulk-upload-dialog';
import { ClientFormDialog, ClientFormDialogData } from '../../../shared/components/client-form-dialog';
import { confirmAction } from '../../../shared/components/confirm-dialog';
import { PageHeader } from '../../../shared/components/page-header';
import { StatusChip } from '../../../shared/components/status-chip';
import { ClientDto, ClientStatusCode } from '../../../shared/data-access/client.model';
import { ClientsApi } from '../../../shared/data-access/clients-api';

/** Mantenimiento de clientes: búsqueda, alta, edición, estado, baja lógica y carga masiva. */
@Component({
  selector: 'app-client-list',
  imports: [
    DatePipe,
    MatTableModule,
    MatPaginatorModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatMenuModule,
    PageHeader,
    StatusChip,
  ],
  templateUrl: './client-list.html',
  styleUrl: './client-list.scss',
})
export class ClientList {
  private readonly clientsApi = inject(ClientsApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);

  protected readonly searchText = signal('');
  private readonly search = toSignal(
    toObservable(this.searchText).pipe(debounceTime(350), distinctUntilChanged()),
    { initialValue: '' },
  );
  protected readonly status = signal<ClientStatusCode | ''>('');
  protected readonly pageSize = signal(10);
  protected readonly pageIndex = linkedSignal({
    source: () => [this.search(), this.status(), this.pageSize()],
    computation: () => 0,
  });

  protected readonly clients = rxResource({
    params: () => ({
      page: this.pageIndex() + 1,
      pageSize: this.pageSize(),
      search: this.search().trim(),
      status: this.status(),
    }),
    stream: ({ params }) => this.clientsApi.list(params),
    defaultValue: EMPTY_PAGE,
  });
  protected readonly page = computed(() => (this.clients.hasValue() ? this.clients.value() : EMPTY_PAGE));
  protected readonly columns = ['identification', 'fullName', 'email', 'phoneNumber', 'address', 'status', 'createdAt', 'actions'];

  protected onPage(event: PageEvent): void {
    this.pageSize.set(event.pageSize);
    this.pageIndex.set(event.pageIndex);
  }

  protected openCreate(): void {
    this.openForm({});
  }

  protected openEdit(client: ClientDto): void {
    this.openForm({ client });
  }

  protected toggleStatus(client: ClientDto): void {
    const next: ClientStatusCode = client.status.code === 'ACT' ? 'INA' : 'ACT';
    this.clientsApi.changeStatus(client.id, next).subscribe(() => {
      this.notifier.success(next === 'ACT' ? 'Cliente activado.' : 'Cliente inactivado.');
      this.clients.reload();
    });
  }

  protected remove(client: ClientDto): void {
    confirmAction(this.dialog, {
      title: 'Eliminar cliente',
      message: `¿Eliminar a ${client.fullName}? No se puede eliminar un cliente con contrato vigente.`,
      confirmText: 'Eliminar',
      danger: true,
    })
      .pipe(
        filter(Boolean),
        switchMap(() => this.clientsApi.delete(client.id)),
      )
      .subscribe(() => {
        this.notifier.success('Cliente eliminado.');
        this.clients.reload();
      });
  }

  protected openBulkUpload(): void {
    const data: BulkUploadDialogData = {
      title: 'Carga masiva de clientes',
      columns: ['firstName', 'lastName', 'identification', 'email', 'phoneNumber', 'address', 'referenceAddress'],
      upload: (file) => this.clientsApi.bulkUpload(file),
    };
    this.dialog
      .open(BulkUploadDialog, { data, width: '640px' })
      .afterClosed()
      .subscribe((result) => {
        if (result) {
          this.notifier.success(`Carga finalizada: ${result.created} creados, ${result.failed} con error.`);
          this.clients.reload();
        }
      });
  }

  private openForm(data: ClientFormDialogData): void {
    this.dialog
      .open(ClientFormDialog, { data, width: '720px' })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.clients.reload());
  }
}
