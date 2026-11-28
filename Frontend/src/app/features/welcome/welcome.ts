import { DatePipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { RoleCode } from '../../core/models/api.model';
import { PageHeader } from '../../shared/components/page-header';
import { StatusChip } from '../../shared/components/status-chip';
import { WelcomeApi } from './welcome-api';

const TURNS_CAPTION: Record<RoleCode, string> = {
  ADMIN: 'Total de turnos atendidos hoy en todas las cajas.',
  GESTOR: 'Turnos que asignaste y que los cajeros atendieron hoy.',
  CAJERO: 'Turnos que atendiste hoy.',
};

/** Pantalla de bienvenida: datos del usuario, turnos atendidos hoy y, para el gestor, pendientes. */
@Component({
  selector: 'app-welcome',
  imports: [DatePipe, RouterLink, MatTableModule, MatButtonModule, PageHeader, StatusChip],
  templateUrl: './welcome.html',
  styleUrl: './welcome.scss',
})
export class Welcome {
  private readonly api = inject(WelcomeApi);

  protected readonly summary = rxResource({ stream: () => this.api.summary() });
  protected readonly data = computed(() => (this.summary.hasValue() ? this.summary.value() : undefined));
  protected readonly turnsCaption = computed(() => {
    const role = this.data()?.user.role.code;
    return role ? TURNS_CAPTION[role] : '';
  });
  protected readonly isGestor = computed(() => this.data()?.user.role.code === 'GESTOR');
  protected readonly pendingColumns = ['username', 'fullName', 'role', 'createdAt', 'status'];
}
