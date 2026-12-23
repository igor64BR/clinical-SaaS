import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  model,
  signal,
} from '@angular/core';
import { maskTime, matchTimes } from './time-input-rules';

let nextId = 0;

/**
 * Desktop time field: `HH:mm` typed with a mask, plus a list of the free times (combobox).
 * Only a time from `times` becomes the value; anything else shows the invalid message.
 */
@Component({
  selector: 'app-time-input',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host {
      display: block;
      position: relative;
    }
    input {
      box-sizing: border-box;
      width: 100%;
      max-width: 200px;
      min-height: 44px;
      padding: var(--app-space-2) var(--app-space-3);
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
      background: transparent;
      color: var(--app-color-text);
      font: inherit;
      font-variant-numeric: tabular-nums;
    }
    input:focus-visible {
      outline: 2px solid var(--app-color-focus);
      outline-offset: 2px;
    }
    input[aria-invalid='true'] {
      border-color: var(--app-color-critical, var(--ion-color-danger));
    }
    ul {
      position: absolute;
      z-index: 10;
      inset-inline-start: 0;
      width: 200px;
      box-sizing: border-box;
      top: calc(100% + var(--app-space-1));
      max-height: calc(44px * 5);
      overflow-y: auto;
      margin: 0;
      padding: var(--app-space-1) 0;
      list-style: none;
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
      background: var(--app-color-surface);
      box-shadow: var(--app-shadow-md, 0 4px 12px rgb(0 0 0 / 12%));
    }
    li {
      display: flex;
      align-items: center;
      min-height: 44px;
      padding: 0 var(--app-space-3);
      color: var(--app-color-text);
      font-variant-numeric: tabular-nums;
      cursor: pointer;
    }
    li.active,
    li:hover {
      background: var(--app-color-primary-subtle);
    }
    li[aria-selected='true'] {
      font-weight: 600;
    }
    .error {
      margin: var(--app-space-1) 0 0;
      color: var(--app-color-critical, var(--ion-color-danger));
      font-size: var(--app-font-label);
    }
  `,
  template: `
    <input
      type="text"
      inputmode="numeric"
      autocomplete="off"
      role="combobox"
      aria-autocomplete="list"
      maxlength="5"
      placeholder="--:--"
      [id]="id + '-input'"
      [value]="text()"
      [attr.aria-label]="ariaLabel()"
      [attr.aria-expanded]="listed()"
      [attr.aria-controls]="listed() ? id + '-list' : null"
      [attr.aria-activedescendant]="activeId()"
      [attr.aria-invalid]="invalid()"
      [attr.aria-describedby]="invalid() ? id + '-error' : null"
      (focus)="open.set(true)"
      (blur)="onBlur()"
      (input)="onInput($any($event.target))"
      (keydown)="onKey($event)"
    />
    @if (listed()) {
      <ul role="listbox" [id]="id + '-list'" [attr.aria-label]="listLabel()">
        @for (time of options(); track time; let i = $index) {
          <li
            role="option"
            [id]="id + '-opt-' + i"
            [class.active]="i === active()"
            [attr.aria-selected]="time === value()"
            (mousedown)="$event.preventDefault(); pick(time)"
          >
            {{ time }}
          </li>
        }
      </ul>
    }
    @if (invalid()) {
      <p class="error" role="alert" [id]="id + '-error'">{{ invalidLabel() }}</p>
    }
  `,
})
export class AppTimeInput {
  /** Free times, `HH:mm`. */
  readonly times = input.required<string[]>();
  readonly value = model<string | null>(null);
  readonly ariaLabel = input.required<string>();
  readonly listLabel = input.required<string>();
  readonly invalidLabel = input.required<string>();

  protected readonly id = `time-input-${nextId++}`;
  protected readonly text = signal('');
  protected readonly open = signal(false);
  protected readonly active = signal(-1);
  protected readonly invalid = signal(false);

  protected readonly options = computed(() => {
    const typed = this.text();
    // Showing the chosen value is not a filter: the whole list stays reachable.
    return typed === this.value() ? this.times() : matchTimes(this.times(), typed);
  });
  protected readonly listed = computed(() => this.open() && this.options().length > 0);
  protected readonly activeId = computed(() =>
    this.open() && this.active() >= 0 ? `${this.id}-opt-${this.active()}` : null,
  );

  constructor() {
    effect(() => {
      this.text.set(this.value() ?? '');
      this.invalid.set(false);
    });
  }

  protected onInput(el: HTMLInputElement): void {
    const masked = maskTime(el.value);
    el.value = masked;
    this.text.set(masked);
    this.open.set(true);
    this.active.set(-1);
    if (masked.length < 5) {
      this.invalid.set(false);
      return;
    }
    if (this.times().includes(masked)) this.pick(masked);
    else this.invalid.set(true);
  }

  protected onKey(event: KeyboardEvent): void {
    const count = this.options().length;
    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        event.preventDefault();
        if (!this.open()) {
          this.open.set(true);
          return;
        }
        if (!count) return;
        const step = event.key === 'ArrowDown' ? 1 : -1;
        this.active.update((i) => (i + step + count) % count);
        return;
      }
      case 'Enter': {
        const time = this.options()[this.active()];
        if (this.open() && time) {
          event.preventDefault();
          this.pick(time);
        }
        return;
      }
      case 'Escape':
        this.open.set(false);
        this.active.set(-1);
        return;
    }
  }

  protected onBlur(): void {
    this.open.set(false);
    this.active.set(-1);
    if (!this.invalid()) this.text.set(this.value() ?? '');
  }

  protected pick(time: string): void {
    this.value.set(time);
    this.text.set(time);
    this.invalid.set(false);
    this.open.set(false);
    this.active.set(-1);
  }
}
