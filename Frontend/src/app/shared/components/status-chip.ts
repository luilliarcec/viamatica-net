import { Component, computed, input } from '@angular/core';
import { StatusDto } from '../../core/models/api.model';

type Tone = 'ok' | 'warn' | 'danger' | 'info' | '';

/** Tono visual por código de estado (usuarios, clientes, contratos, turnos y atenciones). */
const TONES: Record<string, Tone> = {
  ACT: 'ok',
  VIG: 'ok',
  REN: 'info',
  ATE: 'ok',
  '2': 'ok',
  PEN: 'warn',
  ENA: 'info',
  '1': 'info',
  INA: '',
  SUS: '',
  BLO: 'danger',
  CAN: 'danger',
  '3': 'danger',
};

@Component({
  selector: 'app-status-chip',
  template: `<span [class]="tone()">{{ status()?.description ?? '—' }}</span>`,
})
export class StatusChip {
  readonly status = input<StatusDto | null | undefined>(null);
  protected readonly tone = computed(() => `status-chip ${TONES[this.status()?.code ?? ''] ?? ''}`);
}
