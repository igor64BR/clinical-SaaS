import { TestBed } from '@angular/core/testing';
import { AppDateTimePicker, pickerMode } from './date-time-picker.component';

describe('pickerMode', () => {
  it('opens a sheet on touch and a popover on desktop with a mouse', () => {
    expect(pickerMode({ coarse: true, wide: true })).toBe('sheet');
    expect(pickerMode({ coarse: true, wide: false })).toBe('sheet');
    expect(pickerMode({ coarse: false, wide: false })).toBe('sheet');
    expect(pickerMode({ coarse: false, wide: true })).toBe('popover');
  });
});

describe('AppDateTimePicker trigger', () => {
  it('shows the formatted value or the placeholder in a 44 px button', () => {
    const fixture = TestBed.createComponent(AppDateTimePicker);
    fixture.componentRef.setInput('placeholder', 'Escolha data e hora');
    fixture.componentRef.setInput('labels', {
      calendar: 'c',
      slots: 's',
      prevMonth: 'p',
      nextMonth: 'n',
      busy: 'b',
      blocked: 'k',
      today: 't',
    });
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button.trigger')!;
    expect(button.textContent).toContain('Escolha data e hora');
    fixture.componentRef.setInput('date', '2026-12-15');
    fixture.componentRef.setInput('time', '14:30');
    fixture.detectChanges();
    expect(button.textContent).toContain('15/12/2026');
    expect(button.textContent).toContain('14:30');
    expect(button.getAttribute('aria-haspopup')).toBe('dialog');
  });
});
