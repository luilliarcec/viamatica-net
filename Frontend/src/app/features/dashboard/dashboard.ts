import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { ChartConfiguration } from 'chart.js';
import { PageHeader } from '../../shared/components/page-header';
import { AppValidators, controlError } from '../../shared/validators/app-validators';
import { ChartCanvas } from './components/chart-canvas';
import { StatCard } from './components/stat-card';
import { DashboardApi } from './dashboard-api';
import { DateRange } from './dashboard.model';

function today(): Date {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), now.getDate());
}

/** Indicadores de usuarios, cajas, cajeros y gestores filtrados por rango de fechas (solo ADMIN). */
@Component({
  selector: 'app-dashboard',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatDatepickerModule,
    MatButtonModule,
    MatTableModule,
    PageHeader,
    StatCard,
    ChartCanvas,
  ],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  private readonly api = inject(DashboardApi);

  protected readonly errorOf = controlError;
  protected readonly filters = inject(NonNullableFormBuilder).group(
    {
      from: [today(), [Validators.required]],
      to: [today(), [Validators.required]],
    },
    { validators: [AppValidators.dateRange('from', 'to')] },
  );

  private readonly range = signal<DateRange>({ from: today(), to: today() });

  protected readonly indicators = rxResource({
    params: () => this.range(),
    stream: ({ params }) => this.api.indicators(params),
  });
  protected readonly data = computed(() => (this.indicators.hasValue() ? this.indicators.value() : undefined));

  protected readonly cashColumns = ['description', 'state', 'turnsCreated', 'turnsAttended', 'turnsCancelled'];
  protected readonly cashierColumns = ['username', 'fullName', 'attentions', 'attended', 'cancelled'];
  protected readonly gestorColumns = ['username', 'fullName', 'turnsAssigned', 'turnsAttended'];

  protected readonly usersChart = computed<ChartConfiguration | null>(() => {
    const users = this.data()?.users;
    if (!users) {
      return null;
    }
    return {
      type: 'doughnut',
      data: {
        labels: ['Activos', 'Inactivos', 'Bloqueados', 'Pendientes'],
        datasets: [
          {
            data: [users.active, users.inactive, users.blocked, users.pending],
            backgroundColor: ['#2e7d32', '#9e9e9e', '#c62828', '#f9a825'],
          },
        ],
      },
      options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: 'bottom' } } },
    };
  });

  protected readonly cashesChart = computed<ChartConfiguration | null>(() => {
    const cashes = this.data()?.cashes;
    if (!cashes) {
      return null;
    }
    return {
      type: 'bar',
      data: {
        labels: cashes.map((cash) => cash.description),
        datasets: [
          { label: 'Creados', data: cashes.map((cash) => cash.turnsCreated), backgroundColor: '#1565c0' },
          { label: 'Atendidos', data: cashes.map((cash) => cash.turnsAttended), backgroundColor: '#2e7d32' },
          { label: 'Cancelados', data: cashes.map((cash) => cash.turnsCancelled), backgroundColor: '#c62828' },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        scales: { y: { beginAtZero: true, ticks: { precision: 0 } } },
        plugins: { legend: { position: 'bottom' } },
      },
    };
  });

  protected apply(): void {
    if (this.filters.invalid) {
      this.filters.markAllAsTouched();
      return;
    }
    const { from, to } = this.filters.getRawValue();
    this.range.set({ from, to });
  }

  protected resetToToday(): void {
    this.filters.setValue({ from: today(), to: today() });
    this.range.set({ from: today(), to: today() });
  }
}
