import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AppTabPanel, AppTabs, type AppTabItem } from './tabs.component';

@Component({
  imports: [AppTabs, AppTabPanel],
  template: `
    <app-tabs [tabs]="tabs()" [(active)]="active" ariaLabel="Dados" invalidLabel="com erro">
      <app-tab-panel tabId="a"><input id="in-a" /></app-tab-panel>
      <app-tab-panel tabId="b"><input id="in-b" /></app-tab-panel>
      <app-tab-panel tabId="c"><input id="in-c" /></app-tab-panel>
    </app-tabs>
  `,
})
class Host {
  active = signal('a');
  tabs = signal<AppTabItem[]>([
    { id: 'a', label: 'Dados pessoais' },
    { id: 'b', label: 'Endereço' },
    { id: 'c', label: 'Contato' },
  ]);
}

function render() {
  TestBed.configureTestingModule({ imports: [Host] });
  const fixture = TestBed.createComponent(Host);
  document.body.appendChild(fixture.nativeElement);
  fixture.detectChanges();
  const el = fixture.nativeElement as HTMLElement;
  const tabs = () => [...el.querySelectorAll<HTMLElement>('[role="tab"]')];
  const panels = () => [...el.querySelectorAll<HTMLElement>('[role="tabpanel"]')];
  const key = (target: HTMLElement, k: string) => {
    target.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }));
    fixture.detectChanges();
  };
  return { fixture, el, tabs, panels, key, host: fixture.componentInstance };
}

afterEach(() => document.body.replaceChildren());

describe('AppTabs', () => {
  it('exposes tablist, tabs and panels with linked ids', () => {
    const { el, tabs, panels } = render();
    const list = el.querySelector('[role="tablist"]');
    expect(list?.getAttribute('aria-label')).toBe('Dados');
    expect(tabs().map((t) => t.textContent?.trim())).toEqual([
      'Dados pessoais',
      'Endereço',
      'Contato',
    ]);
    tabs().forEach((tab, i) => {
      expect(tab.getAttribute('aria-controls')).toBe(panels()[i].id);
      expect(panels()[i].getAttribute('aria-labelledby')).toBe(tab.id);
    });
  });

  it('shows only the active panel but keeps every panel in the DOM', () => {
    const { tabs, panels, fixture, host } = render();
    expect(panels().map((p) => p.hidden)).toEqual([false, true, true]);
    expect(tabs().map((t) => t.getAttribute('aria-selected'))).toEqual(['true', 'false', 'false']);
    expect(tabs().map((t) => t.tabIndex)).toEqual([0, -1, -1]);
    tabs()[1].click();
    fixture.detectChanges();
    expect(host.active()).toBe('b');
    expect(panels().map((p) => p.hidden)).toEqual([true, false, true]);
    expect(document.getElementById('in-c')).not.toBeNull();
  });

  it('moves focus and selection with arrows, wrapping at the ends', () => {
    const { tabs, key, host } = render();
    tabs()[0].focus();
    key(tabs()[0], 'ArrowRight');
    expect(host.active()).toBe('b');
    expect(document.activeElement).toBe(tabs()[1]);
    key(tabs()[1], 'ArrowLeft');
    key(tabs()[0], 'ArrowLeft');
    expect(host.active()).toBe('c');
    key(tabs()[2], 'ArrowRight');
    expect(host.active()).toBe('a');
  });

  it('moves from the focused tab even when it is not the selected one', () => {
    const { tabs, key, host } = render();
    tabs()[2].focus();
    key(tabs()[2], 'ArrowLeft');
    expect(host.active()).toBe('b');
  });

  it('jumps to first and last with Home and End', () => {
    const { tabs, key, host } = render();
    key(tabs()[0], 'End');
    expect(host.active()).toBe('c');
    key(tabs()[2], 'Home');
    expect(host.active()).toBe('a');
  });

  it('flags a tab with an error visually and for screen readers', () => {
    const { tabs, fixture, host } = render();
    host.tabs.update((list) => list.map((t) => (t.id === 'b' ? { ...t, invalid: true } : t)));
    fixture.detectChanges();
    const flagged = tabs()[1];
    expect(flagged.querySelector('[data-tab-error]')).not.toBeNull();
    expect(flagged.textContent).toContain('com erro');
    expect(tabs()[0].querySelector('[data-tab-error]')).toBeNull();
  });

  it('falls back to the first tab when the selected one disappears', () => {
    const { fixture, host, tabs } = render();
    host.active.set('b');
    fixture.detectChanges();
    host.tabs.set([
      { id: 'a', label: 'Dados pessoais' },
      { id: 'c', label: 'Contato' },
    ]);
    fixture.detectChanges();
    fixture.detectChanges();
    expect(host.active()).toBe('a');
    expect(tabs().filter((t) => t.getAttribute('aria-selected') === 'true')).toHaveLength(1);
  });

  it('makes each tabpanel focusable', () => {
    const { panels } = render();
    expect(panels().every((p) => p.getAttribute('tabindex') === '0')).toBe(true);
  });
});
