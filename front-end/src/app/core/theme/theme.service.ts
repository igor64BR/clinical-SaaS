import { DOCUMENT } from '@angular/common';
import { inject, Injectable, signal } from '@angular/core';

export type ThemeChoice = 'system' | 'light' | 'dark';

const STORAGE_KEY = 'clinical.theme';
const DARK_CLASS = 'ion-palette-dark';

/** D-66: follows prefers-color-scheme until the user picks light or dark. */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly query = this.document.defaultView?.matchMedia?.('(prefers-color-scheme: dark)');
  private readonly choiceState = signal<ThemeChoice>(this.read());
  readonly choice = this.choiceState.asReadonly();

  constructor() {
    this.apply();
    this.query?.addEventListener('change', () => this.apply());
  }

  set(choice: ThemeChoice): void {
    this.choiceState.set(choice);
    try {
      if (choice === 'system') localStorage.removeItem(STORAGE_KEY);
      else localStorage.setItem(STORAGE_KEY, choice);
    } catch {
      // Storage can be blocked; the choice still applies for this session.
    }
    this.apply();
  }

  isDark(): boolean {
    const choice = this.choiceState();
    return choice === 'system' ? !!this.query?.matches : choice === 'dark';
  }

  private apply(): void {
    this.document.documentElement.classList.toggle(DARK_CLASS, this.isDark());
  }

  private read(): ThemeChoice {
    try {
      const value = localStorage.getItem(STORAGE_KEY);
      return value === 'light' || value === 'dark' ? value : 'system';
    } catch {
      return 'system';
    }
  }
}
