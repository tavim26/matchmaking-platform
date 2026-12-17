import { Component, DestroyRef, ElementRef, effect, inject, input, viewChild } from '@angular/core';
import {
  CategoryScale,
  Chart,
  LineController,
  LineElement,
  LinearScale,
  PointElement,
  Tooltip,
} from 'chart.js';
import { RatingPoint } from '../../models/player.models';
import { gameModeLabel } from '../../utils/game-mode';
import { ThemeService } from '../../services/theme.service';

Chart.register(LineController, LineElement, PointElement, CategoryScale, LinearScale, Tooltip);

@Component({
  selector: 'app-rating-chart',
  templateUrl: './rating-chart.html',
  styleUrl: './rating-chart.scss',
})
export class RatingChart {
  readonly points = input.required<RatingPoint[]>();

  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('chartCanvas');
  private readonly theme = inject(ThemeService);
  private chart: Chart | null = null;

  constructor() {
    effect(() => {
      // Reading isDark() makes the chart redraw with the new colors when the theme changes.
      this.theme.isDark();
      this.draw(this.points());
    });
    
    inject(DestroyRef).onDestroy(() => this.chart?.destroy());
  }

  private draw(points: RatingPoint[]): void {
    this.chart?.destroy();

    const element = this.canvas().nativeElement;
    const primary = this.resolveColor(element, '--mat-sys-primary');
    const muted = this.resolveColor(element, '--mat-sys-on-surface-variant');
    const gridColor = this.resolveColor(element, '--mat-sys-outline-variant');

    this.chart = new Chart(element, {
      type: 'line',
      data: {
        labels: points.map((point) =>
          new Date(point.at).toLocaleDateString('en-US', { month: 'short', day: 'numeric' }),
        ),
        datasets: [
          {
            data: points.map((point) => point.rating),
            borderColor: primary,
            backgroundColor: primary,
            borderWidth: 2,
            pointRadius: 3,
            pointHoverRadius: 5,
            tension: 0.3,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { mode: 'index', intersect: false },
        plugins: {
          tooltip: {
            displayColors: false,
            callbacks: {
              title: (items) => new Date(points[items[0].dataIndex].at).toLocaleString(),
              label: (item) => {
                const point = points[item.dataIndex];
                const change = point.change > 0 ? `+${point.change}` : `${point.change}`;
                return `Rating ${point.rating} (${change}), ${gameModeLabel(point.mode)}`;
              },
            },
          },
        },
        scales: {
          x: {
            grid: { display: false },
            ticks: { color: muted, maxTicksLimit: 8 },
          },
          y: {
            grid: { color: gridColor },
            ticks: { color: muted },
          },
        },
      },
    });
  }

  private resolveColor(element: HTMLElement, variable: string): string {
    element.style.color = `var(${variable})`;
    const color = getComputedStyle(element).color;
    element.style.color = '';
    return color;
  }
}