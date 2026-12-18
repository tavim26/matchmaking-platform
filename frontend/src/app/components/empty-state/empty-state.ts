import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'app-empty-state',
  imports: [MatIconModule],
  template: `
    <span class="icon-wrap" aria-hidden="true">
      <mat-icon>{{ icon() }}</mat-icon>
    </span>
    <p class="title">{{ title() }}</p>
    @if (text()) {
      <p class="text">{{ text() }}</p>
    }
    <div class="actions"><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-2);
      padding: var(--space-8) var(--space-4);
      text-align: center;
      animation: fade-in var(--motion-slow) var(--ease-standard) both;
    }

    .icon-wrap {
      display: grid;
      place-items: center;
      width: 56px;
      height: 56px;
      margin-bottom: var(--space-2);
      border-radius: 50%;
      color: var(--mat-sys-primary);
      background-color: color-mix(in srgb, var(--mat-sys-primary) 12%, transparent);
    }

    .title {
      margin: 0;
      font: var(--mat-sys-title-medium);
      color: var(--mat-sys-on-surface);
    }

    .text {
      max-width: 360px;
      margin: 0;
      color: var(--mat-sys-on-surface-variant);
    }

    .actions:not(:empty) {
      margin-top: var(--space-3);
    }
  `,
})
export class EmptyState {
  readonly icon = input('inbox');
  readonly title = input.required<string>();
  readonly text = input('');
}