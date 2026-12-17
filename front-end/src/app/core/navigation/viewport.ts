import { DestroyRef, inject, Injectable, signal } from '@angular/core';

/** D-64 breakpoint: tabs below 992 px, side menu from 992 px up. */
@Injectable({ providedIn: 'root' })
export class Viewport {
  private readonly desktopState = signal(false);
  readonly desktop = this.desktopState.asReadonly();

  constructor() {
    if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') return;
    const query = window.matchMedia('(min-width: 992px)');
    this.desktopState.set(query.matches);
    const listener = (event: MediaQueryListEvent) => this.desktopState.set(event.matches);
    query.addEventListener('change', listener);
    inject(DestroyRef).onDestroy(() => query.removeEventListener('change', listener));
  }
}
