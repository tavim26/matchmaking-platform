import { Component, DestroyRef, ElementRef, effect, inject, input, viewChild } from '@angular/core';
import {
  CategoryScale,
  Chart,
  Filler,
  LineController,
  LineElement,
  LinearScale,
  PointElement,
  Tooltip,
} from 'chart.js';
import { RatingPoint } from '../../models/player.models';
import { gameModeLabel } from '../../utils/game-mode';
import { ThemeService } from '../../services/theme.service';

Chart.register(
  LineController,
  LineElement,
  PointElement,
  CategoryScale,
  LinearScale,
  Tooltip,
  Filler,
);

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
  /** Only the first draw is animated; theme changes redraw instantly. */
  private animated = false;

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
    const surface = this.resolveColor(element, '--mat-sys-surface-container-low');
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const animate = !this.animated && !reduceMotion;
    this.animated = true;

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
            borderWidth: 2.5,
            fill: 'start',
            backgroundColor: (context) => {
              const area = context.chart.chartArea;
              if (!area) {
                return 'transparent';
              }
              const gradient = context.chart.ctx.createLinearGradient(0, area.top, 0, area.bottom);
              gradient.addColorStop(0, this.withAlpha(primary, 0.28));
              gradient.addColorStop(1, this.withAlpha(primary, 0));
              return gradient;
            },
            pointRadius: points.length > 30 ? 0 : 3,
            pointHoverRadius: 6,
            pointBackgroundColor: surface,
            pointBorderColor: primary,
            pointBorderWidth: 2,
            pointHoverBackgroundColor: primary,
            tension: 0.35,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        animation: animate ? { duration: 900, easing: 'easeOutCubic' } : false,
        interaction: { mode: 'index', intersect: false },
        plugins: {
          tooltip: {
            displayColors: false,
            padding: 10,
            cornerRadius: 8,
            titleFont: { weight: 600 },
            callbacks: {
              title: (items) =>
                new Date(points[items[0].dataIndex].at).toLocaleString('en-US', {
                  month: 'short',
                  day: 'numeric',
                  year: 'numeric',
                  hour: '2-digit',
                  minute: '2-digit',
                }),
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
            border: { display: false },
            grid: { display: false },
            ticks: { color: muted, maxTicksLimit: 8, maxRotation: 0 },
          },
          y: {
            border: { display: false },
            grid: { color: gridColor },
            ticks: { color: muted, maxTicksLimit: 6 },
          },
        },
      },
    });
  }

  /** Turns "rgb(r, g, b)" into "rgba(r, g, b, alpha)". */
  private withAlpha(color: string, alpha: number): string {
    const match = color.match(/[\d.]+/g);
    if (!match || match.length < 3) {
      return color;
    }
    return `rgba(${match[0]}, ${match[1]}, ${match[2]}, ${alpha})`;
  }

  private resolveColor(element: HTMLElement, variable: string): string {
    element.style.color = `var(${variable})`;
    const color = getComputedStyle(element).color;
    element.style.color = '';
    return color;
  }
}