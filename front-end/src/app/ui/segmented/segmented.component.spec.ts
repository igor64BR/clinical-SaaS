import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AppSegmented } from './segmented.component';

@Component({
  imports: [AppSegmented],
  template: `<app-segmented [options]="options" [(value)]="value" ariaLabel="Visão" />`,
})
class Host {
  options = [
    { value: 'dia', label: 'Dia' },
    { value: 'semana', label: 'Semana' },
    { value: 'mes', label: 'Mês' },
  ];
  value = signal('dia');
}

function render() {
  TestBed.configureTestingModule({ imports: [Host] });
  const fixture = TestBed.createComponent(Host);
  document.body.appendChild(fixture.nativeElement);
  fixture.detectChanges();
  const radios = () =>
    [...fixture.nativeElement.querySelectorAll('[role="radio"]')] as HTMLElement[];
  return { fixture, radios, host: fixture.componentInstance };
}

afterEach(() => document.body.replaceChildren());

describe('AppSegmented', () => {
  it('is a radiogroup with the selected option checked', () => {
    const { fixture, radios } = render();
    expect(
      fixture.nativeElement.querySelector('[role="radiogroup"]').getAttribute('aria-label'),
    ).toBe('Visão');
    expect(radios().map((r) => r.getAttribute('aria-checked'))).toEqual(['true', 'false', 'false']);
    expect(radios().map((r) => r.tabIndex)).toEqual([0, -1, -1]);
  });

  it('selects on click', () => {
    const { fixture, radios, host } = render();
    radios()[2].click();
    fixture.detectChanges();
    expect(host.value()).toBe('mes');
  });

  it('moves with arrows, wrapping', () => {
    const { fixture, radios, host } = render();
    radios()[0].dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    fixture.detectChanges();
    expect(host.value()).toBe('semana');
    radios()[0].dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true }));
    radios()[0].dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true }));
    expect(host.value()).toBe('mes');
  });
});
