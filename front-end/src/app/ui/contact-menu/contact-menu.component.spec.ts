import { TestBed } from '@angular/core/testing';
import { ActionSheetController } from '@ionic/angular/action-sheet-controller';
import { translocoTesting } from '../../i18n/testing';
import { AppContactMenu, menuPlacement } from './contact-menu.component';

const PHONE = {
  display: '(11) 91234-5678',
  telHref: 'tel:+5511912345678',
  whatsAppHref: 'https://wa.me/5511912345678',
  copyText: '(11) 91234-5678',
};

function mockMedia(touch: boolean): void {
  vi.stubGlobal(
    'matchMedia',
    (query: string) =>
      ({
        matches: touch,
        media: query,
        addEventListener: vi.fn(),
        removeEventListener: vi.fn(),
      }) as unknown,
  );
}

function render(touch: boolean) {
  mockMedia(touch);
  const present = vi.fn();
  const onDidDismiss = vi.fn().mockResolvedValue({});
  const create = vi.fn().mockResolvedValue({ present, onDidDismiss });
  TestBed.configureTestingModule({
    imports: [AppContactMenu, translocoTesting()],
    providers: [{ provide: ActionSheetController, useValue: { create } }],
  });
  const fixture = TestBed.createComponent(AppContactMenu);
  for (const [key, value] of Object.entries(PHONE)) fixture.componentRef.setInput(key, value);
  fixture.detectChanges();
  const el = fixture.nativeElement as HTMLElement;
  const trigger = el.querySelector<HTMLButtonElement>('button.link')!;
  return { fixture, el, trigger, create, present };
}

afterEach(() => vi.unstubAllGlobals());

describe('AppContactMenu', () => {
  it('renders the number as an underlined link-like trigger with menu semantics', () => {
    const { trigger } = render(false);
    expect(trigger.textContent?.trim()).toBe(PHONE.display);
    expect(trigger.getAttribute('aria-haspopup')).toBe('menu');
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
  });

  describe('desktop', () => {
    it('opens an anchored menu with Call, WhatsApp and Copy number', () => {
      const { fixture, el, trigger } = render(false);
      trigger.click();
      fixture.detectChanges();
      const items = [...el.querySelectorAll<HTMLElement>('[role="menuitem"]')];
      expect(items.map((i) => i.textContent?.trim())).toEqual([
        'Ligar',
        'Enviar WhatsApp',
        'Copiar número',
      ]);
      expect(items[0].getAttribute('href')).toBe(PHONE.telHref);
      expect(items[1].getAttribute('href')).toBe(PHONE.whatsAppHref);
      expect(items[1].getAttribute('rel')).toContain('noopener');
      expect(trigger.getAttribute('aria-expanded')).toBe('true');
    });

    it('closes on Escape and returns focus to the trigger', () => {
      const { fixture, el, trigger } = render(false);
      document.body.appendChild(el);
      trigger.click();
      fixture.detectChanges();
      el.querySelector('[role="menu"]')!.dispatchEvent(
        new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }),
      );
      fixture.detectChanges();
      expect(el.querySelector('[role="menu"]')).toBeNull();
      expect(document.activeElement).toBe(trigger);
      el.remove();
    });

    it('focuses the first item when it opens and closes after choosing a link', async () => {
      const { fixture, el, trigger } = render(false);
      document.body.appendChild(el);
      trigger.click();
      fixture.detectChanges();
      await fixture.whenStable();
      const first = el.querySelector<HTMLElement>('[role="menuitem"]')!;
      expect(document.activeElement).toBe(first);
      first.addEventListener('click', (e) => e.preventDefault());
      first.click();
      fixture.detectChanges();
      expect(el.querySelector('[role="menu"]')).toBeNull();
      el.remove();
    });

    it('closes on outside click', () => {
      const { fixture, el, trigger } = render(false);
      trigger.click();
      fixture.detectChanges();
      document.body.click();
      fixture.detectChanges();
      expect(el.querySelector('[role="menu"]')).toBeNull();
    });

    it('moves between items with arrow keys', () => {
      const { fixture, el, trigger } = render(false);
      document.body.appendChild(el);
      trigger.click();
      fixture.detectChanges();
      const items = [...el.querySelectorAll<HTMLElement>('[role="menuitem"]')];
      items[0].focus();
      items[0].dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true }));
      expect(document.activeElement).toBe(items[1]);
      items[1].dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowUp', bubbles: true }));
      expect(document.activeElement).toBe(items[0]);
      el.remove();
    });

    it('copies the number and confirms with a status message', async () => {
      const writeText = vi.fn().mockResolvedValue(undefined);
      vi.stubGlobal('navigator', { clipboard: { writeText } });
      const { fixture, el, trigger } = render(false);
      trigger.click();
      fixture.detectChanges();
      el.querySelector<HTMLButtonElement>('button[role="menuitem"]')!.click();
      await fixture.whenStable();
      fixture.detectChanges();
      expect(writeText).toHaveBeenCalledWith(PHONE.copyText);
      expect(el.querySelector('[role="menu"]')).toBeNull();
      expect(el.querySelector('[role="status"]')?.textContent).toContain('Número copiado');
    });
  });

  it('closes when focus leaves the menu by Tab, keeps it open while focus stays inside', () => {
    const { fixture, el, trigger } = render(false);
    document.body.appendChild(el);
    const outside = document.createElement('button');
    document.body.appendChild(outside);
    trigger.click();
    fixture.detectChanges();
    const first = el.querySelector<HTMLElement>('[role="menuitem"]')!;
    first.dispatchEvent(new FocusEvent('focusout', { bubbles: true, relatedTarget: trigger }));
    fixture.detectChanges();
    expect(el.querySelector('[role="menu"]')).not.toBeNull();
    first.dispatchEvent(new FocusEvent('focusout', { bubbles: true, relatedTarget: outside }));
    fixture.detectChanges();
    expect(el.querySelector('[role="menu"]')).toBeNull();
    el.remove();
    outside.remove();
  });

  it('tells the user when the clipboard is unavailable', async () => {
    vi.stubGlobal('navigator', {
      clipboard: { writeText: vi.fn().mockRejectedValue(new Error('denied')) },
    });
    const { fixture, el, trigger } = render(false);
    trigger.click();
    fixture.detectChanges();
    el.querySelector<HTMLButtonElement>('button[role="menuitem"]')!.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(el.querySelector('[role="menu"]')).toBeNull();
    expect(el.querySelector('[role="status"]')?.textContent).toContain('Não foi possível copiar');
    expect(el.querySelector('[role="status"]')?.textContent).not.toContain('Número copiado');
  });

  describe('touch', () => {
    it('opens an action sheet with Call, WhatsApp and Cancel, no inline menu', async () => {
      const { fixture, el, trigger, create, present } = render(true);
      trigger.click();
      fixture.detectChanges();
      await fixture.whenStable();
      expect(el.querySelector('[role="menu"]')).toBeNull();
      expect(create).toHaveBeenCalledTimes(1);
      const options = create.mock.calls[0][0];
      expect(options.buttons.map((b: { text: string }) => b.text)).toEqual([
        'Ligar',
        'Enviar WhatsApp',
        'Cancelar',
      ]);
      expect(options.buttons.at(-1).role).toBe('cancel');
      expect(present).toHaveBeenCalled();
    });

    it('ignores repeated taps while the sheet is open', async () => {
      const { fixture, trigger, create } = render(true);
      trigger.click();
      trigger.click();
      fixture.detectChanges();
      await fixture.whenStable();
      expect(create).toHaveBeenCalledTimes(1);
    });

    it('opens WhatsApp in the same tab (a popup would be blocked on iOS)', async () => {
      const { fixture, trigger, create } = render(true);
      const loc = { href: '' };
      vi.stubGlobal('location', loc);
      const open = vi.fn();
      vi.stubGlobal('open', open);
      trigger.click();
      fixture.detectChanges();
      await fixture.whenStable();
      create.mock.calls[0][0].buttons[1].handler();
      expect(loc.href).toBe(PHONE.whatsAppHref);
      expect(open).not.toHaveBeenCalled();
    });
  });
});

describe('menuPlacement', () => {
  it('anchors below the link, left-aligned with it', () => {
    expect(menuPlacement({ left: 300, top: 100, bottom: 144 }, 220, 170, 1280, 800)).toEqual({
      left: 0,
      above: false,
    });
  });

  it('shifts left so it never crosses the right edge', () => {
    const p = menuPlacement({ left: 1200, top: 100, bottom: 144 }, 220, 170, 1280, 800);
    expect(1200 + p.left + 220).toBeLessThanOrEqual(1272);
  });

  it('flips above near the bottom edge', () => {
    expect(menuPlacement({ left: 10, top: 700, bottom: 744 }, 220, 170, 1280, 800).above).toBe(
      true,
    );
  });
});
