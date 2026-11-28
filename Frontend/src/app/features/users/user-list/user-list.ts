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
import { MatTabsModule } from '@angular/material/tabs';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Observable, debounceTime, distinctUntilChanged, filter, switchMap } from 'rxjs';
import { SessionStore } from '../../../core/auth/session-store';
import { EMPTY_PAGE } from '../../../core/models/api.model';
import { UserDto, UserStatusCode } from '../../../core/models/user.model';
import { Notifier } from '../../../core/ui/notifier';
import { BulkUploadDialog, BulkUploadDialogData } from '../../../shared/components/bulk-upload-dialog';
import { confirmAction } from '../../../shared/components/confirm-dialog';
import { PageHeader } from '../../../shared/components/page-header';
import { StatusChip } from '../../../shared/components/status-chip';
import { CatalogsApi } from '../../../shared/data-access/catalogs-api';
import { UserFormDialog, UserFormDialogData } from '../components/user-form-dialog';
import { UsersApi } from '../users-api';

type ManagedStatus = Exclude<UserStatusCode, 'PEN'>;

const STATUS_ACTIONS: Record<ManagedStatus, { label: string; icon: string; done: string }> = {
  ACT: { label: 'Activar', icon: 'check_circle', done: 'Usuario activado.' },
  INA: { label: 'Inactivar', icon: 'pause_circle', done: 'Usuario inactivado.' },
  BLO: { label: 'Bloquear', icon: 'lock', done: 'Usuario bloqueado.' },
};

/**
 * Administración de usuarios.
 * ADMIN: todos los usuarios, edición, estados, aprobación, eliminación y carga masiva.
 * GESTOR: alta de usuarios (quedan pendientes) y consulta de los que creó.
 */
@Component({
  selector: 'app-user-list',
  imports: [
    DatePipe,
    MatTableModule,
    MatPaginatorModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatMenuModule,
    MatTabsModule,
    MatTooltipModule,
    PageHeader,
    StatusChip,
  ],
  templateUrl: './user-list.html',
  styleUrl: './user-list.scss',
})
export class UserList {
  private readonly usersApi = inject(UsersApi);
  private readonly catalogs = inject(CatalogsApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly session = inject(SessionStore);

  protected readonly isAdmin = computed(() => this.session.role() === 'ADMIN');
  protected readonly statusActions = Object.entries(STATUS_ACTIONS) as [ManagedStatus, (typeof STATUS_ACTIONS)[ManagedStatus]][];

  protected readonly roles = toSignal(this.catalogs.roles(), { initialValue: [] });
  protected readonly statuses = toSignal(this.catalogs.userStatuses(), { initialValue: [] });

  // Filtros
  protected readonly searchText = signal('');
  private readonly search = toSignal(
    toObservable(this.searchText).pipe(debounceTime(350), distinctUntilChanged()),
    { initialValue: '' },
  );
  protected readonly roleId = signal<number | null>(null);
  protected readonly status = signal<UserStatusCode | ''>('');
  protected readonly pageSize = signal(10);
  /** Vuelve a la primera página cuando cambia un filtro. */
  protected readonly pageIndex = linkedSignal({
    source: () => [this.search(), this.roleId(), this.status(), this.pageSize()],
    computation: () => 0,
  });

  protected readonly users = rxResource({
    params: () => ({
      page: this.pageIndex() + 1,
      pageSize: this.pageSize(),
      search: this.search().trim(),
      roleId: this.roleId(),
      status: this.status(),
    }),
    stream: ({ params }) => this.usersApi.list(params),
    defaultValue: EMPTY_PAGE,
  });
  protected readonly page = computed(() => (this.users.hasValue() ? this.users.value() : EMPTY_PAGE));

  protected readonly pending = rxResource({
    params: () => (this.isAdmin() ? true : undefined),
    stream: () => this.usersApi.pendingApproval(),
    defaultValue: [],
  });
  protected readonly pendingUsers = computed(() => (this.pending.hasValue() ? this.pending.value() : []));

  protected readonly columns = computed(() =>
    this.isAdmin()
      ? ['username', 'fullName', 'email', 'identification', 'role', 'status', 'createdBy', 'actions']
      : ['username', 'fullName', 'email', 'identification', 'role', 'status', 'createdAt'],
  );
  protected readonly pendingColumns = ['username', 'fullName', 'email', 'role', 'createdBy', 'createdAt', 'actions'];

  protected onPage(event: PageEvent): void {
    this.pageSize.set(event.pageSize);
    this.pageIndex.set(event.pageIndex);
  }

  protected clearFilters(): void {
    this.searchText.set('');
    this.roleId.set(null);
    this.status.set('');
  }

  protected openCreate(): void {
    this.openForm({ creatorRole: this.session.role() ?? 'GESTOR' });
  }

  protected openEdit(user: UserDto): void {
    this.openForm({ user, creatorRole: 'ADMIN' });
  }

  protected openBulkUpload(): void {
    const data: BulkUploadDialogData = {
      title: 'Carga masiva de gestores y cajeros',
      columns: ['username', 'email', 'identification', 'firstName', 'lastName', 'role', 'password'],
      upload: (file) => this.usersApi.bulkUpload(file),
    };
    this.dialog
      .open(BulkUploadDialog, { data, width: '640px' })
      .afterClosed()
      .subscribe((result) => {
        if (result) {
          this.notifier.success(`Carga finalizada: ${result.created} creados, ${result.failed} con error.`);
          this.refresh();
        }
      });
  }

  protected changeStatus(user: UserDto, status: ManagedStatus): void {
    this.runAndRefresh(this.usersApi.changeStatus(user.id, status), STATUS_ACTIONS[status].done);
  }

  protected approve(user: UserDto): void {
    this.runAndRefresh(this.usersApi.approve(user.id), `Usuario ${user.username} aprobado.`);
  }

  protected reject(user: UserDto): void {
    this.confirmThen(
      {
        title: 'Rechazar usuario',
        message: `¿Rechazar a ${user.username}? El usuario se eliminará.`,
        confirmText: 'Rechazar',
        danger: true,
      },
      () => this.usersApi.reject(user.id),
      `Usuario ${user.username} rechazado.`,
    );
  }

  protected remove(user: UserDto): void {
    this.confirmThen(
      {
        title: 'Eliminar usuario',
        message: `¿Eliminar a ${user.username}? Ya no podrá iniciar sesión.`,
        confirmText: 'Eliminar',
        danger: true,
      },
      () => this.usersApi.delete(user.id),
      'Usuario eliminado.',
    );
  }

  private openForm(data: UserFormDialogData): void {
    this.dialog
      .open(UserFormDialog, { data, width: '720px' })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.refresh();
        }
      });
  }

  private confirmThen(
    confirm: Parameters<typeof confirmAction>[1],
    action: () => Observable<void>,
    successMessage: string,
  ): void {
    confirmAction(this.dialog, confirm)
      .pipe(
        filter(Boolean),
        switchMap(() => action()),
      )
      .subscribe(() => {
        this.notifier.success(successMessage);
        this.refresh();
      });
  }

  private runAndRefresh(request$: Observable<void>, successMessage: string): void {
    request$.subscribe(() => {
      this.notifier.success(successMessage);
      this.refresh();
    });
  }

  private refresh(): void {
    this.users.reload();
    if (this.isAdmin()) {
      this.pending.reload();
    }
  }
}
