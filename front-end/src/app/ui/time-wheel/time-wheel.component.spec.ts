import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AppTimeWheel } from './time-wheel.component';

@Component({
  imports: [AppTimeWheel],
  template: `<app-time-wheel
    [times]="times()"
    [(value)]="value"
    hourLabel="Hora"
    minuteLabel="Minuto"
    ariaLabel="Horário"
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
  const col = (kind: string) => el.querySelector<HTMLElement>(`[data-col="${kind}"]`)!;
  const values = (kind: string) =>
    [...col(kind).querySelectorAll<HTMLElement>('[role="option"]')].map((o) => o.dataset['value']);
  const key = (kind: string, k: string) => {
    col(kind).dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }));
    fixture.detectChanges();
  };
  return { fixture, el, col, values, key, host: fixture.componentInstance };
}

afterEach(() => document.body.replaceChildren());

describe('AppTimeWheel', () => {
  it('exposes one listbox per column with options and aria-selected', () => {
    const { el, col } = render();
    expect(el.querySelectorAll('[role="listbox"]').length).toBe(2);
    expect(col('hour').getAttribute('aria-label')).toBe('Hora');
    const selected = col('hour').querySelector('[aria-selected="true"]');
    expect(selected?.textContent?.trim()).toBe('09');
    expect(col('hour').getAttribute('aria-activedescendant')).toBe(selected?.id);
  });

  it('lists only hours and minutes that are free', () => {
    const { values } = render();
    expect(values('hour')).toEqual(['09', '10', '14']);
    expect(values('minute')).toEqual(['00', '30']);
  });

  it('updates minutes when the hour changes', () => {
    const { values, key, host } = render();
    key('hour', 'ArrowDown');
    expect(host.value()).toBe('10:00');
    expect(values('minute')).toEqual(['00']);
    key('hour', 'End');
    expect(host.value()).toBe('14:15');
    expect(values('minute')).toEqual(['15']);
  });

  it('moves the minute with arrows and never lands on a busy one', () => {
    const { key, host } = render();
    key('minute', 'ArrowDown');
    expect(host.value()).toBe('09:30');
    key('minute', 'ArrowDown');
    expect(host.value()).toBe('09:30');
    key('minute', 'Home');
    expect(host.value()).toBe('09:00');
  });

  it('selects by click', () => {
    const { el, fixture, host } = render();
    el.querySelector<HTMLElement>('[data-col="minute"] [data-value="30"]')!.click();
    fixture.detectChanges();
    expect(host.value()).toBe('09:30');
  });
});
