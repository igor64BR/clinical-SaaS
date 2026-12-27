import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Viewport } from '../../core/navigation/viewport';
import { AppDurationField } from './duration-field.component';

@Component({
  imports: [AppDurationField, ReactiveFormsModule],
  template: `<app-duration-field
    [formControl]="control"
    label="Antecedência"
    amountLabel="Quantidade"
    unitLabel="Unidade de tempo"
    [unitNames]="{ hours: 'horas', days: 'dias' }"
  />`,
})
class Host {
  readonly control = new FormControl<number>(24, { nonNullable: true });
}

function mount(desktop: boolean, value = 24) {
  TestBed.configureTestingModule({
    imports: [Host],
    providers: [{ provide: Viewport, useValue: { desktop: signal(desktop) } }],
  });
  const fixture = TestBed.createComponent(Host);
  fixture.componentInstance.control.setValue(value);
  fixture.detectChanges();
  const el = fixture.nativeElement as HTMLElement;
  return { fixture, el, control: fixture.componentInstance.control };
}

const amount = (el: HTMLElement) => el.querySelector<HTMLInputElement>('input')!;
const unit = (el: HTMLElement) => el.querySelector<HTMLSelectElement>('select')!;

describe('AppDurationField', () => {
  describe('desktop', () => {
    it('opens a multiple of a day in days', () => {
      const { el } = mount(true, 48);
      expect(amount(el).value).toBe('2');
      expect(unit(el).value).toBe('days');
    });

    it('clamps a typed amount and keeps the last value when emptied', () => {
      const { fixture, el, control } = mount(true, 5);
      amount(el).value = '200';
      amount(el).dispatchEvent(new Event('change'));
      fixture.detectChanges();
      expect(control.value).toBe(168);
      expect(amount(el).value).toBe('168');
      amount(el).value = '';
      amount(el).dispatchEvent(new Event('change'));
      expect(control.value).toBe(168);
    });

    it('converts when the unit changes, keeping the time', () => {
      const { fixture, el, control } = mount(true, 24);
      unit(el).value = 'hours';
      unit(el).dispatchEvent(new Event('change'));
      fixture.detectChanges();
      expect(control.value).toBe(24);
      expect(amount(el).value).toBe('24');
      control.setValue(36);
      fixture.detectChanges();
      unit(el).value = 'days';
      unit(el).dispatchEvent(new Event('change'));
      expect(control.value).toBe(48);
    });

    it('marks touched on blur and honours disabled', () => {
      const { fixture, el, control } = mount(true);
      amount(el).dispatchEvent(new Event('blur'));
      expect(control.touched).toBe(true);
      control.disable();
      fixture.detectChanges();
      expect(amount(el).disabled).toBe(true);
      expect(unit(el).disabled).toBe(true);
    });
  });

  describe('phone', () => {
    it('rolls only amounts inside the range and picks by click and keyboard', () => {
      const { fixture, el, control } = mount(false, 48);
      const [amountCol, unitCol] = el.querySelectorAll<HTMLElement>('[role="listbox"]');
      expect(amountCol.querySelectorAll('[role="option"]')).toHaveLength(8);
      amountCol.querySelector<HTMLElement>('[data-value="3"]')!.click();
      expect(control.value).toBe(72);
      amountCol.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown' }));
      expect(control.value).toBe(96);
      unitCol.querySelector<HTMLElement>('[data-value="hours"]')!.click();
      fixture.detectChanges();
      expect(control.value).toBe(96);
      expect(
        el.querySelectorAll('[role="listbox"]')[0].querySelectorAll('[role="option"]'),
      ).toHaveLength(169);
    });

    it('ignores the rollers when disabled', () => {
      const { fixture, el, control } = mount(false, 48);
      control.disable();
      fixture.detectChanges();
      const col = el.querySelector<HTMLElement>('[role="listbox"]')!;
      expect(col.getAttribute('tabindex')).toBe('-1');
      col.querySelector<HTMLElement>('[data-value="3"]')!.click();
      expect(control.value).toBe(48);
    });
  });
});
