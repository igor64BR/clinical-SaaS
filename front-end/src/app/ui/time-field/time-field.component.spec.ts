import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Viewport } from '../../core/navigation/viewport';
import { AppTimeField } from './time-field.component';

@Component({
  imports: [AppTimeField],
  template: `<app-time-field
    [times]="['09:00', '09:30']"
    [(value)]="value"
    ariaLabel="Horário"
    hourLabel="Hora"
    minuteLabel="Minuto"
    listLabel="Horários livres"
    invalidLabel="Horário indisponível"
  />`,
})
class Host {
  value = signal<string | null>('09:00');
}

function render(desktop: boolean) {
  TestBed.configureTestingModule({
    imports: [Host],
    providers: [{ provide: Viewport, useValue: { desktop: signal(desktop) } }],
  });
  const fixture = TestBed.createComponent(Host);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('AppTimeField', () => {
  it('shows the roller below the desktop breakpoint', () => {
    const el = render(false);
    expect(el.querySelector('app-time-wheel')).not.toBeNull();
    expect(el.querySelector('app-time-input')).toBeNull();
  });

  it('shows the typed HH:mm field on desktop', () => {
    const el = render(true);
    expect(el.querySelector('app-time-input input')).not.toBeNull();
    expect(el.querySelector('app-time-wheel')).toBeNull();
  });
});
