import { Injectable, computed, signal } from '@angular/core';

export type ThemeMode = 'system' | 'light' | 'dark';

const STORAGE_KEY = 'theme-mode';
const ORDER: ThemeMode[] = ['system', 'light', 'dark'];

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly media = window.matchMedia('(prefers-color-scheme: dark)');
  private readonly systemDark = signal(this.media.matches);
  private readonly modeSignal = signal<ThemeMode>(this.readStoredMode());

  readonly mode = this.modeSignal.asReadonly();
  readonly isDark = computed(() =>
    this.modeSignal() === 'system' ? this.systemDark() : this.modeSignal() === 'dark',
  );

  constructor() {
    this.media.addEventListener('change', (event) => this.systemDark.set(event.matches));
    this.apply(this.modeSignal());
  }

  setMode(mode: ThemeMode): void {
    this.apply(mode);
    this.modeSignal.set(mode);
    localStorage.setItem(STORAGE_KEY, mode);
  }

  cycle(): void {
    const next = ORDER[(ORDER.indexOf(this.modeSignal()) + 1) % ORDER.length];
    this.setMode(next);
  }

  private apply(mode: ThemeMode): void {
    document.documentElement.style.colorScheme = mode === 'system' ? 'light dark' : mode;
  }

  private readStoredMode(): ThemeMode {
    const stored = localStorage.getItem(STORAGE_KEY);
    return ORDER.includes(stored as ThemeMode) ? (stored as ThemeMode) : 'system';
  }
}