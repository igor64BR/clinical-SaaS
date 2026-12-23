import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AppTimeInput } from './time-input.component';
import { maskTime } from './time-input-rules';

@Component({
  imports: [AppTimeInput],
  template: `<app-time-input
    [times]="times()"
    [(value)]="value"
    ariaLabel="Horário"
    listLabel="Horários livres"
    invalidLabel="Horário indisponível"
  />`,
})
class Host {
  times = signal(['09:00', '09:30', '10:00', '14:15']);
  value = signal<string | null>('09:00');
}

function render() {
  TestBed.configureTestingModule({ imports: [Host] });
  const fixture = TestBed.createComponent(Host);
  document.body.appendChild(fixture.nativeElement);
  fixture.detectChanges();
  const el = fixture.nativeElement as HTMLElement;
  const input = el.querySelector<HTMLInputElement>('input')!;
  const type = (text: string) => {
    input.value = text;
    input.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
  };
  const key = (k: string) => {
    input.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }));
    fixture.detectChanges();
  };
  const options = () =>
    [...el.querySelectorAll<HTMLElement>('[role="option"]')].map((o) => o.textContent?.trim());
  return { fixture, el, input, type, key, options, host: fixture.componentInstance };
}

afterEach(() => document.body.replaceChildren());

describe('maskTime', () => {
  it('formats digits progressively as HH:mm', () => {
    expect(maskTime('')).toBe('');
    expect(maskTime('0')).toBe('0');
    expect(maskTime('09')).toBe('09');
    expect(maskTime('093')).toBe('09:3');
    expect(maskTime('0930')).toBe('09:30');
    expect(maskTime('09:305')).toBe('09:30');
    expect(maskTime('ab9x')).toBe('9');
  });
});

describe('AppTimeInput', () => {
  it('is a numeric combobox showing the current value', () => {
    const { input } = render();
    expect(input.getAttribute('role')).toBe('combobox');
    expect(input.getAttribute('inputmode')).toBe('numeric');
    expect(input.getAttribute('aria-label')).toBe('Horário');
    expect(input.value).toBe('09:00');
  });

  it('opens the free list on focus and filters it by the typed prefix', () => {
    const { input, type, options, fixture } = render();
    input.dispatchEvent(new FocusEvent('focus'));
    fixture.detectChanges();
    expect(input.getAttribute('aria-expanded')).toBe('true');
    type('09');
    expect(options()).toEqual(['09:00', '09:30']);
  });

  it('masks typing and picks a free time when complete', () => {
    const { input, type, host } = render();
    type('0930');
    expect(input.value).toBe('09:30');
    expect(host.value()).toBe('09:30');
  });

  it('rejects a complete time that is not free and keeps the previous value', () => {
    const { el, input, type, host } = render();
    type('1100');
    expect(host.value()).toBe('09:00');
    expect(input.getAttribute('aria-invalid')).toBe('true');
    expect(el.textContent).toContain('Horário indisponível');
  });

  it('restores the chosen value on blur after partial typing', () => {
    const { input, type, host, fixture } = render();
    type('1');
    input.dispatchEvent(new FocusEvent('blur'));
    fixture.detectChanges();
    expect(input.value).toBe('09:00');
    expect(host.value()).toBe('09:00');
  });

  it('picks from the list with arrows and Enter, closes on Escape', () => {
    const { input, key, host } = render();
    input.dispatchEvent(new FocusEvent('focus'));
    key('ArrowDown');
    key('ArrowDown');
    key('Enter');
    expect(host.value()).toBe('09:30');
    expect(input.value).toBe('09:30');
    expect(input.getAttribute('aria-expanded')).toBe('false');
    key('ArrowDown');
    expect(input.getAttribute('aria-expanded')).toBe('true');
    key('Escape');
    expect(input.getAttribute('aria-expanded')).toBe('false');
  });

  it('picks a time by clicking an option', () => {
    const { el, input, host, fixture } = render();
    input.dispatchEvent(new FocusEvent('focus'));
    fixture.detectChanges();
    const opt = [...el.querySelectorAll<HTMLElement>('[role="option"]')].find(
      (o) => o.textContent?.trim() === '14:15',
    )!;
    opt.dispatchEvent(new MouseEvent('mousedown', { bubbles: true }));
    fixture.detectChanges();
    expect(host.value()).toBe('14:15');
    expect(input.value).toBe('14:15');
  });
});
