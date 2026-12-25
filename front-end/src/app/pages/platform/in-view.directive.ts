import { Directive, ElementRef, OnDestroy, afterNextRender, inject, output } from '@angular/core';

/** Emits once each time the host scrolls into view (infinite scroll sentinel). No-op without IntersectionObserver. */
@Directive({ selector: '[appInView]' })
export class InViewDirective implements OnDestroy {
  readonly inView = output<void>();
  private observer: IntersectionObserver | null = null;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  constructor() {
    afterNextRender(() => {
      if (typeof IntersectionObserver === 'undefined') return;
      this.observer = new IntersectionObserver((entries) => {
        if (entries.some((entry) => entry.isIntersecting)) this.inView.emit();
      });
      this.observer.observe(this.host);
    });
  }

  ngOnDestroy(): void {
    this.observer?.disconnect();
  }
}
