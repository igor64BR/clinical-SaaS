import { Directive, effect, inject, input, TemplateRef, ViewContainerRef } from '@angular/core';
import { SessionStore } from './session.store';

/** `*hasPermission="'units.manage'"` or a list (any of them). Only hides UI; the server decides. */
// Name fixed by the app-shell spec (`*hasPermission`).
// eslint-disable-next-line @angular-eslint/directive-selector
@Directive({ selector: '[hasPermission]' })
export class HasPermissionDirective {
  readonly hasPermission = input.required<string | readonly string[]>();

  private readonly template = inject(TemplateRef<unknown>);
  private readonly container = inject(ViewContainerRef);
  private readonly session = inject(SessionStore);
  private shown = false;

  constructor() {
    effect(() => {
      const wanted = this.hasPermission();
      const list = typeof wanted === 'string' ? [wanted] : wanted;
      const permissions = this.session.permissions();
      const allowed = list.some((p) => permissions.has(p));
      if (allowed && !this.shown) {
        this.container.createEmbeddedView(this.template);
      } else if (!allowed && this.shown) {
        this.container.clear();
      }
      this.shown = allowed;
    });
  }
}
