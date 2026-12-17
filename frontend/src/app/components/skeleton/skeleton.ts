import { Component, computed, input } from '@angular/core';

export type SkeletonVariant = 'rows' | 'cards' | 'table' | 'block';

@Component({
  selector: 'app-skeleton',
  templateUrl: './skeleton.html',
  styleUrl: './skeleton.scss',
  host: {
    'aria-busy': 'true',
    'aria-label': 'Loading',
    role: 'status',
    '[class]': "'skeleton-' + variant()",
  },
})
export class Skeleton {
  readonly variant = input<SkeletonVariant>('rows');
  readonly count = input(3);
  /** Height of the 'block' variant, in px. */
  readonly height = input(240);

  protected readonly items = computed(() => Array.from({ length: this.count() }, (_, i) => i));
}