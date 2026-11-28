import { Component, ElementRef, afterRenderEffect, input, viewChild } from '@angular/core';
import Chart, { ChartConfiguration } from 'chart.js/auto';

/** Envoltorio mínimo de Chart.js: crea el gráfico y lo actualiza cuando cambia la configuración. */
@Component({
  selector: 'app-chart-canvas',
  template: `<div class="chart-box" [style.height.px]="height()"><canvas #canvas [attr.aria-label]="label()" role="img"></canvas></div>`,
  styles: `
    .chart-box {
      position: relative;
      width: 100%;
    }
  `,
})
export class ChartCanvas {
  readonly config = input.required<ChartConfiguration>();
  readonly label = input.required<string>();
  readonly height = input(260);

  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  private chart: Chart | null = null;

  constructor() {
    afterRenderEffect({
      write: (onCleanup) => {
        const config = this.config();
        this.chart?.destroy();
        this.chart = new Chart(this.canvas().nativeElement, config);
        onCleanup(() => {
          this.chart?.destroy();
          this.chart = null;
        });
      },
    });
  }
}
