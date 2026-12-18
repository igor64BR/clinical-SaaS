import { TestBed } from '@angular/core/testing';
import { AppIcon } from './icon.component';

function render(inputs: Record<string, unknown>) {
  const fixture = TestBed.createComponent(AppIcon);
  for (const [key, value] of Object.entries(inputs)) {
    fixture.componentRef.setInput(key, value);
  }
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('AppIcon', () => {
  it('renders a Lucide svg with 1.5 stroke and 20 px by default', () => {
    const svg = render({ name: 'inbox' }).querySelector('svg');
    expect(svg).not.toBeNull();
    expect(svg?.getAttribute('stroke-width')).toBe('1.5');
    expect(svg?.getAttribute('width')).toBe('20');
    expect(svg?.getAttribute('height')).toBe('20');
  });

  it('supports the 24 px size', () => {
    const svg = render({ name: 'inbox', size: 24 }).querySelector('svg');
    expect(svg?.getAttribute('width')).toBe('24');
  });

  it('is decorative (aria-hidden) when it has no label', () => {
    const host = render({ name: 'inbox' });
    expect(host.getAttribute('aria-hidden')).toBe('true');
    expect(host.getAttribute('role')).toBeNull();
  });

  it('is exposed as an image when it has a label', () => {
    const host = render({ name: 'triangle-alert', label: 'Erro' });
    expect(host.getAttribute('aria-hidden')).toBeNull();
    expect(host.getAttribute('role')).toBe('img');
    expect(host.getAttribute('aria-label')).toBe('Erro');
  });
});
