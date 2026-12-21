import { TestBed } from '@angular/core/testing';
import { AppStatusBadge } from './status-badge.component';

function render(inputs: Record<string, unknown>) {
  const fixture = TestBed.createComponent(AppStatusBadge);
  for (const [key, value] of Object.entries(inputs)) fixture.componentRef.setInput(key, value);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('AppStatusBadge', () => {
  it('renders the text and the tone class', () => {
    const el = render({ tone: 'warning', label: 'Aguardando' });
    expect(el.textContent).toContain('Aguardando');
    expect(el.querySelector('.badge--warning')).not.toBeNull();
  });

  it('always shows an icon for critical', () => {
    const el = render({ tone: 'critical', label: 'Alergia grave' });
    expect(el.querySelector('app-icon')).not.toBeNull();
  });

  it('shows no icon for neutral by default', () => {
    const el = render({ tone: 'neutral', label: 'Inativa' });
    expect(el.querySelector('app-icon')).toBeNull();
  });

  it('fails in dev when the text is missing', () => {
    expect(() => render({ tone: 'info', label: '' })).toThrow(/text/i);
  });
});
