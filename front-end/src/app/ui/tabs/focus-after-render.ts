import { type Injector, afterNextRender } from '@angular/core';

/** Focuses the first element matching `selector` once the next render ran (a tab became visible). */
export function focusAfterRender(
  root: HTMLElement | null | undefined,
  selector: string,
  injector: Injector,
): void {
  afterNextRender(() => (root ?? document).querySelector<HTMLElement>(selector)?.focus(), {
    injector,
  });
}
