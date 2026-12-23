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
const MENU_WIDTH = 220;
const MENU_HEIGHT = 170;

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
    '(focusout)': 'onFocusOut($event)',
    '(window:resize)': 'close(false)',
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
      position: fixed;
      z-index: 10;
      display: grid;
      min-width: 220px;
      max-width: calc(100vw - 16px);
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
        <div
          class="menu"
          role="menu"
          [attr.aria-label]="t('contactMenu.label')"
          [style.left.px]="position().left"
          [style.top.px]="position().top"
          [style.bottom.px]="position().bottom"
        >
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
      <span class="status" role="status">{{
        copied() ? t('contactMenu.copied') : copyFailed() ? t('contactMenu.copyFailed') : ''
      }}</span>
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
  readonly copyFailed = signal(false);
  readonly position = signal<{ left: number; top: number | null; bottom: number | null }>({
    left: 0,
    top: null,
    bottom: null,
  });

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  private readonly sheets = inject(ActionSheetController);
  private readonly transloco = inject(TranslocoService);
  private sheetOpen = false;
  private copiedTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.copiedTimer);
      document.removeEventListener('scroll', this.onScroll, true);
    });
  }

  toggle(): void {
    if (isTouchContext()) {
      void this.openSheet();
      return;
    }
    if (this.open()) {
      this.close(false);
      return;
    }
    this.place();
    this.open.set(true);
    document.addEventListener('scroll', this.onScroll, true);
    focusAfterRender(this.host.nativeElement, '[role="menuitem"]', this.injector);
  }

  /** Anchors the fixed menu to the link: clamped to the right edge, flipped above when low. */
  private place(): void {
    const rect = this.host.nativeElement.querySelector('.link')?.getBoundingClientRect();
    if (!rect) return;
    const left = Math.max(8, Math.min(rect.left, window.innerWidth - MENU_WIDTH - 8));
    const flip = window.innerHeight - rect.bottom < MENU_HEIGHT && rect.top > MENU_HEIGHT;
    this.position.set(
      flip
        ? { left, top: null, bottom: window.innerHeight - rect.top + 4 }
        : { left, top: rect.bottom + 4, bottom: null },
    );
  }

  private readonly onScroll = (): void => this.close(false);

  onFocusOut(event: FocusEvent): void {
    const next = event.relatedTarget as Node | null;
    if (this.open() && next && !this.host.nativeElement.contains(next)) this.close(false);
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
    this.copied.set(ok);
    this.copyFailed.set(!ok);
    clearTimeout(this.copiedTimer);
    this.copiedTimer = setTimeout(() => {
      this.copied.set(false);
      this.copyFailed.set(false);
    }, COPIED_MS);
  }

  close(restoreFocus: boolean): void {
    this.open.set(false);
    document.removeEventListener('scroll', this.onScroll, true);
    if (restoreFocus) this.host.nativeElement.querySelector<HTMLElement>('.link')?.focus();
  }

  private items(): HTMLElement[] {
    return [...this.host.nativeElement.querySelectorAll<HTMLElement>('[role="menuitem"]')];
  }

  private async openSheet(): Promise<void> {
    if (this.sheetOpen) return;
    this.sheetOpen = true;
    try {
      const t = (key: string) => this.transloco.translate(key);
      const sheet = await this.sheets.create({
        header: this.display(),
        buttons: [
          { text: t('contactMenu.call'), handler: () => this.go(this.telHref()) },
          { text: t('contactMenu.whatsApp'), handler: () => this.go(this.whatsAppHref()) },
          { text: t('common.cancel'), role: 'cancel' },
        ],
      });
      await sheet.present();
      await sheet.onDidDismiss?.();
    } finally {
      this.sheetOpen = false;
      this.host.nativeElement.querySelector<HTMLElement>('.link')?.focus();
    }
  }

  /** Same-tab navigation: a popup opened after the sheet's async handler is blocked on iOS. */
  private go(href: string): void {
    window.location.href = href;
  }
}
