import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  inject,
  input,
  signal,
} from '@angular/core';
import { ActionSheetController } from '@ionic/angular/action-sheet-controller';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { isTouchContext } from '../../core/platform';
import { focusAfterRender } from '../tabs/focus-after-render';

const COPIED_MS = 2500;

/**
 * Phone number as an underlined link that opens the contact menu (design-system).
 * Touch: action sheet (Call, WhatsApp). Desktop: menu anchored to the link (Call, WhatsApp, Copy).
 */
@Component({
  selector: 'app-contact-menu',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective],
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(keydown)': 'onKeydown($event)',
  },
  styles: `
    :host {
      position: relative;
      display: inline-block;
    }
    .link {
      min-height: 44px;
      padding: 0;
      border: 0;
      background: none;
      color: var(--app-color-accent);
      font: inherit;
      text-decoration: underline;
      text-underline-offset: 3px;
      cursor: pointer;
    }
    .menu {
      position: absolute;
      z-index: 10;
      top: 100%;
      left: 0;
      display: grid;
      min-width: 220px;
      margin-top: var(--app-space-1);
      padding: var(--app-space-1);
      border: 1px solid var(--app-color-border-strong);
      border-radius: var(--app-radius-md);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .item {
      display: flex;
      align-items: center;
      min-height: 44px;
      padding: 0 var(--app-space-3);
      border: 0;
      border-radius: var(--app-radius-sm);
      background: none;
      color: var(--app-color-text);
      font: inherit;
      text-align: left;
      text-decoration: none;
      cursor: pointer;
    }
    .item:hover {
      background: var(--app-color-primary-subtle);
    }
    .status {
      margin-left: var(--app-space-2);
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <button
        type="button"
        class="link"
        aria-haspopup="menu"
        [attr.aria-expanded]="open()"
        (click)="toggle()"
      >
        {{ display() }}
      </button>
      @if (open()) {
        <div class="menu" role="menu" [attr.aria-label]="t('contactMenu.label')">
          <a class="item" role="menuitem" [href]="telHref()" (click)="close(false)">
            {{ t('contactMenu.call') }}
          </a>
          <a
            class="item"
            role="menuitem"
            [href]="whatsAppHref()"
            target="_blank"
            rel="noopener noreferrer"
            (click)="close(false)"
          >
            {{ t('contactMenu.whatsApp') }}
          </a>
          <button type="button" class="item" role="menuitem" (click)="copy()">
            {{ t('contactMenu.copy') }}
          </button>
        </div>
      }
      <span class="status" role="status">{{ copied() ? t('contactMenu.copied') : '' }}</span>
    </ng-container>
  `,
})
export class AppContactMenu {
  /** Number as shown to the user. */
  readonly display = input.required<string>();
  readonly telHref = input.required<string>();
  readonly whatsAppHref = input.required<string>();
  /** Text placed on the clipboard by "Copy number". */
  readonly copyText = input.required<string>();

  readonly open = signal(false);
  readonly copied = signal(false);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  private readonly sheets = inject(ActionSheetController);
  private readonly transloco = inject(TranslocoService);
  private copiedTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.copiedTimer));
  }

  toggle(): void {
    if (isTouchContext()) {
      void this.openSheet();
      return;
    }
    this.open.update((v) => !v);
    if (this.open()) {
      focusAfterRender(this.host.nativeElement, '[role="menuitem"]', this.injector);
    }
  }

  onDocumentClick(event: Event): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node))
      this.open.set(false);
  }

  onKeydown(event: KeyboardEvent): void {
    if (!this.open()) return;
    if (event.key === 'Escape') {
      event.preventDefault();
      this.close(true);
      return;
    }
    const step = { ArrowDown: 1, ArrowUp: -1 }[event.key];
    const items = this.items();
    if (step === undefined && event.key !== 'Home' && event.key !== 'End') return;
    event.preventDefault();
    const at = items.indexOf(document.activeElement as HTMLElement);
    const next =
      event.key === 'Home'
        ? 0
        : event.key === 'End'
          ? items.length - 1
          : (at + (step as number) + items.length) % items.length;
    items[next]?.focus();
  }

  async copy(): Promise<void> {
    let ok = true;
    try {
      await navigator.clipboard.writeText(this.copyText());
    } catch {
      ok = false; // insecure context or permission denied: never claim it was copied
    }
    this.close(true);
    if (!ok) return;
    this.copied.set(true);
    clearTimeout(this.copiedTimer);
    this.copiedTimer = setTimeout(() => this.copied.set(false), COPIED_MS);
  }

  close(restoreFocus: boolean): void {
    this.open.set(false);
    if (restoreFocus) this.host.nativeElement.querySelector<HTMLElement>('.link')?.focus();
  }

  private items(): HTMLElement[] {
    return [...this.host.nativeElement.querySelectorAll<HTMLElement>('[role="menuitem"]')];
  }

  private async openSheet(): Promise<void> {
    const t = (key: string) => this.transloco.translate(key);
    const sheet = await this.sheets.create({
      header: this.display(),
      buttons: [
        { text: t('contactMenu.call'), handler: () => this.go(this.telHref(), false) },
        { text: t('contactMenu.whatsApp'), handler: () => this.go(this.whatsAppHref(), true) },
        { text: t('common.cancel'), role: 'cancel' },
      ],
    });
    await sheet.present();
  }

  private go(href: string, newTab: boolean): void {
    if (newTab) window.open(href, '_blank', 'noopener,noreferrer');
    else window.location.href = href;
  }
}
