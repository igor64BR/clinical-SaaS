import { TestBed } from '@angular/core/testing';
import { AppDateTimePanel, PickerLabels } from './date-time-panel.component';

const labels: PickerLabels = {
  calendar: 'Calendario',
  slots: 'Horarios',
  prevMonth: 'Mes anterior',
  nextMonth: 'Proximo mes',
  busy: 'ocupado',
  blocked: 'bloqueado',
  today: 'hoje',
};

async function render(inputs: Record<string, unknown> = {}) {
  const fixture = TestBed.createComponent(AppDateTimePanel);
  const base: Record<string, unknown> = {
    labels,
    today: '2026-12-20',
    date: '2026-12-15',
    ...inputs,
  };
  for (const [key, value] of Object.entries(base)) fixture.componentRef.setInput(key, value);
  document.body.append(fixture.nativeElement);
  fixture.detectChanges();
  await fixture.whenStable();
  return fixture;
}

const el = (f: { nativeElement: HTMLElement }) => f.nativeElement;
const day = (f: { nativeElement: HTMLElement }, iso: string) =>
  el(f).querySelector<HTMLButtonElement>(`[data-date="${iso}"]`)!;
const key = async (f: Awaited<ReturnType<typeof render>>, target: HTMLElement, k: string) => {
  target.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }));
  f.detectChanges();
  await f.whenStable();
};

afterEach(() => document.body.replaceChildren());

describe('AppDateTimePanel calendar', () => {
  it('shows the month title, Sunday-first weekdays and 31 days', async () => {
    const f = await render();
    expect(el(f).querySelector('.cal__title')?.textContent?.toLowerCase()).toContain('dezembro');
    expect(el(f).querySelectorAll('.cal__weekday')).toHaveLength(7);
    expect(el(f).querySelectorAll('[data-date]')).toHaveLength(31);
  });

  it('marks today and the selected day without relying on color', async () => {
    const f = await render();
    expect(day(f, '2026-12-20').getAttribute('aria-current')).toBe('date');
    expect(day(f, '2026-12-15').getAttribute('aria-selected')).toBe('true');
    expect(day(f, '2026-12-20').textContent).toContain('hoje');
  });

  it('selects a day on click', async () => {
    const f = await render();
    day(f, '2026-12-18').click();
    f.detectChanges();
    expect(f.componentInstance.date()).toBe('2026-12-18');
  });

  it('keeps a single tab stop (roving tabindex)', async () => {
    const f = await render();
    const stops = el(f).querySelectorAll('[data-date]:not([tabindex="-1"])');
    expect(stops).toHaveLength(1);
    expect((stops[0] as HTMLElement).dataset['date']).toBe('2026-12-15');
  });

  it.each([
    ['ArrowRight', '2026-12-16'],
    ['ArrowLeft', '2026-12-14'],
    ['ArrowDown', '2026-12-22'],
    ['ArrowUp', '2026-12-08'],
    ['Home', '2026-12-13'],
    ['End', '2026-12-19'],
  ])('moves focus with %s', async (k, expected) => {
    const f = await render();
    await key(f, day(f, '2026-12-15'), k);
    expect(document.activeElement).toBe(day(f, expected));
  });

  it('moves a month with PageDown and PageUp', async () => {
    const f = await render();
    await key(f, day(f, '2026-12-15'), 'PageDown');
    expect(el(f).querySelector('.cal__title')?.textContent?.toLowerCase()).toContain('janeiro');
    expect(document.activeElement).toBe(day(f, '2027-01-15'));
    await key(f, day(f, '2027-01-15'), 'PageUp');
    expect(document.activeElement).toBe(day(f, '2026-12-15'));
  });

  it('crosses the month edge with ArrowRight', async () => {
    const f = await render({ date: '2026-12-31' });
    await key(f, day(f, '2026-12-31'), 'ArrowRight');
    expect(document.activeElement).toBe(day(f, '2027-01-01'));
  });

  it('disables blocked and out-of-range days', async () => {
    const f = await render({ blockedDates: ['2026-12-25'], min: '2026-12-10' });
    expect(day(f, '2026-12-25').disabled).toBe(true);
    expect(day(f, '2026-12-25').textContent).toContain('bloqueado');
    expect(day(f, '2026-12-09').disabled).toBe(true);
    day(f, '2026-12-25').click();
    expect(f.componentInstance.date()).toBe('2026-12-15');
  });
});

describe('AppDateTimePanel slots', () => {
  const slots = (f: { nativeElement: HTMLElement }) =>
    el(f).querySelectorAll<HTMLButtonElement>('.slot');

  it('lists 24 h slots with tabular numerals for the working window', async () => {
    const f = await render({ startHour: 8, endHour: 10, stepMinutes: 30 });
    expect([...slots(f)].map((s) => s.dataset['time'])).toEqual([
      '08:00',
      '08:30',
      '09:00',
      '09:30',
    ]);
    expect(el(f).querySelector('.slots')?.className).toContain('tabular');
  });

  it('shows busy as disabled, with visible text and not selectable', async () => {
    const f = await render({ startHour: 14, endHour: 15, busyTimes: ['14:00'] });
    const busy = el(f).querySelector<HTMLButtonElement>('[data-time="14:00"]')!;
    expect(busy.disabled).toBe(true);
    expect(busy.dataset['state']).toBe('busy');
    expect(busy.textContent).toContain('ocupado');
    busy.click();
    expect(f.componentInstance.time()).toBeNull();
  });

  it('shows blocked with text and selects a free slot', async () => {
    const f = await render({ startHour: 9, endHour: 10, blockedTimes: ['09:30'] });
    const blocked = el(f).querySelector<HTMLButtonElement>('[data-time="09:30"]')!;
    expect(blocked.dataset['state']).toBe('blocked');
    expect(blocked.textContent).toContain('bloqueado');
    const free = el(f).querySelector<HTMLButtonElement>('[data-time="09:00"]')!;
    expect(free.dataset['state']).toBe('free');
    free.click();
    f.detectChanges();
    expect(f.componentInstance.time()).toBe('09:00');
    expect(free.getAttribute('aria-pressed')).toBe('true');
    expect(free.dataset['state']).toBe('selected');
  });

  it('hides slots until a date is chosen', async () => {
    const f = await render({ date: null });
    expect(slots(f)).toHaveLength(0);
  });
});
