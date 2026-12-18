import { Component, computed, effect, input, signal } from '@angular/core';

/** Animates a number from 0 to `value`. Shows the final value at once for reduced motion. */
@Component({
  selector: 'app-count-up',
  template: `{{ display() }}`,
  host: { style: 'font-variant-numeric: tabular-nums' },
})
export class CountUp {
  readonly value = input.required<number>();
  /** Adds a "+" in front of positive numbers. */
  readonly signed = input(false);
  readonly duration = input(900);

  private readonly current = signal(0);

  protected readonly display = computed(() => {
    const rounded = Math.round(this.current());
    return this.signed() && rounded > 0 ? `+${rounded}` : `${rounded}`;
  });

  constructor() {
    effect((onCleanup) => {
      const target = this.value();
      const duration = this.duration();

      if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
        this.current.set(target);
        return;
      }

      const start = performance.now();
      let frame = 0;
      const tick = (now: number) => {
        const progress = Math.min(1, (now - start) / duration);
        const eased = 1 - Math.pow(1 - progress, 3);
        this.current.set(target * eased);
        if (progress < 1) {
          frame = requestAnimationFrame(tick);
        }
      };
      frame = requestAnimationFrame(tick);
      onCleanup(() => cancelAnimationFrame(frame));
    });
  }
}