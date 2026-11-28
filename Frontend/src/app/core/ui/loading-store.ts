import { Service, computed, signal } from '@angular/core';

/** Cuenta las peticiones HTTP en curso para mostrar el indicador de carga global. */
@Service()
export class LoadingStore {
  private readonly pending = signal(0);

  readonly isLoading = computed(() => this.pending() > 0);

  start(): void {
    this.pending.update((count) => count + 1);
  }

  stop(): void {
    this.pending.update((count) => Math.max(0, count - 1));
  }
}
