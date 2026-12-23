import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  inject,
  input,
  model,
} from '@angular/core';

export interface AppTabItem {
  id: string;
  label: string;
  /** Shows the error indicator; the panel may be hidden while its fields are invalid. */
  invalid?: boolean;
}

let nextUid = 0;

/**
 * Tablist for grouped forms. Panels (`app-tab-panel`) stay in the DOM and are only hidden,
 * so validation, focus and a single submit keep working across tabs.
 */
@Component({
  selector: 'app-tabs',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host {
      display: block;
    }
    .tablist {
      display: flex;
      gap: var(--app-space-1);
      margin-bottom: var(--app-space-4);
      border-bottom: 1px solid var(--app-color-border-strong);
    }
    .tab {
      display: inline-flex;
      flex: 1 1 0;
      min-width: 0;
      align-items: center;
      justify-content: center;
      gap: var(--app-space-2);
      min-height: 44px;
      padding: var(--app-space-1) var(--app-space-2);
      border: 0;
      border-bottom: 3px solid transparent;
      background: none;
      color: var(--app-color-text-muted);
      font: inherit;
      font-weight: 500;
      line-height: 1.2;
      text-align: center;
      overflow-wrap: anywhere;
      cursor: pointer;
    }
    .tab[aria-selected='true'] {
      border-bottom-color: var(--app-color-accent);
      color: var(--app-color-accent);
    }
    .tab:hover {
      background: var(--app-color-primary-subtle);
    }
    .dot {
      flex: none;
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: var(--app-status-critical-fg);
    }
    .sr-only {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip-path: inset(50%);
      white-space: nowrap;
    }
  `,
  template: `
    <div class="tablist" role="tablist" [attr.aria-label]="ariaLabel()">
      @for (tab of tabs(); track tab.id) {
        <button
          type="button"
          class="tab"
          role="tab"
          [id]="tabDomId(tab.id)"
          [attr.aria-selected]="active() === tab.id"
          [attr.aria-controls]="panelDomId(tab.id)"
          [tabindex]="active() === tab.id ? 0 : -1"
          (click)="active.set(tab.id)"
          (keydown)="onKeydown($event)"
        >
          {{ tab.label }}
          @if (tab.invalid) {
            <span class="dot" data-tab-error aria-hidden="true"></span>
            <span class="sr-only">{{ invalidLabel() }}</span>
          }
        </button>
      }
    </div>
    <ng-content />
  `,
})
export class AppTabs {
  readonly tabs = input.required<AppTabItem[]>();
  /** Accessible name of the tablist. */
  readonly ariaLabel = input('');
  /** Screen-reader text appended to a tab that has an error. */
  readonly invalidLabel = input('');
  /** Id of the selected tab. */
  readonly active = model.required<string>();

  private readonly uid = nextUid++;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  constructor() {
    // A selected tab that disappeared (e.g. the guardian tab) falls back to the first valid one.
    effect(() => {
      const ids = this.tabs().map((t) => t.id);
      if (ids.length > 0 && !ids.includes(this.active())) this.active.set(ids[0]);
    });
  }

  tabDomId(id: string): string {
    return `app-tab-${this.uid}-${id}`;
  }

  panelDomId(id: string): string {
    return `app-tabpanel-${this.uid}-${id}`;
  }

  onKeydown(event: KeyboardEvent): void {
    const ids = this.tabs().map((t) => t.id);
    if (ids.length === 0) return;
    const focused = (event.currentTarget as HTMLElement | null)?.id;
    const at = Math.max(
      ids.findIndex((id) => this.tabDomId(id) === focused),
      0,
    );
    const target = {
      ArrowRight: (at + 1) % ids.length,
      ArrowLeft: (at - 1 + ids.length) % ids.length,
      Home: 0,
      End: ids.length - 1,
    }[event.key];
    if (target === undefined) return;
    event.preventDefault();
    this.active.set(ids[target]);
    this.host.nativeElement.querySelector<HTMLElement>(`#${this.tabDomId(ids[target])}`)?.focus();
  }
}

/** Content of one tab; hidden (not removed) while another tab is selected. */
@Component({
  selector: 'app-tab-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    role: 'tabpanel',
    tabindex: '0',
    '[id]': 'tabs.panelDomId(tabId())',
    '[attr.aria-labelledby]': 'tabs.tabDomId(tabId())',
    '[hidden]': 'tabs.active() !== tabId()',
  },
  styles: `
    :host {
      gap: var(--app-space-4);
    }
    :host(:not([hidden])) {
      display: grid;
    }
  `,
  template: `<ng-content />`,
})
export class AppTabPanel {
  readonly tabId = input.required<string>();
  protected readonly tabs = inject(AppTabs);
}
