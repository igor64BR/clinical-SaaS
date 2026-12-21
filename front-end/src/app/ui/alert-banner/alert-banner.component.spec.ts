import { TestBed } from '@angular/core/testing';
import { AppAlertBanner } from './alert-banner.component';

function render(inputs: Record<string, unknown>) {
  const fixture = TestBed.createComponent(AppAlertBanner);
  for (const [key, value] of Object.entries(inputs)) fixture.componentRef.setInput(key, value);
  fixture.detectChanges();
  return fixture;
}

describe('AppAlertBanner', () => {
  it('shows icon, title and body', () => {
    const el = render({ tone: 'info', title: 'Aviso', body: 'Texto' }).nativeElement as HTMLElement;
    expect(el.querySelector('app-icon')).not.toBeNull();
    expect(el.textContent).toContain('Aviso');
    expect(el.textContent).toContain('Texto');
  });

  it('uses role alert for critical and status otherwise', () => {
    const critical = render({ tone: 'critical', title: 'Erro' }).nativeElement as HTMLElement;
    expect(critical.querySelector('[role="alert"]')).not.toBeNull();
    const info = render({ tone: 'info', title: 'Info' }).nativeElement as HTMLElement;
    expect(info.querySelector('[role="status"]')).not.toBeNull();
  });

  it('emits dismissed from the close button when dismissible', () => {
    const fixture = render({
      tone: 'warning',
      title: 'Aviso',
      dismissible: true,
      dismissLabel: 'Fechar',
    });
    let closed = 0;
    fixture.componentInstance.dismissed.subscribe(() => closed++);
    (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('button')!.click();
    expect(closed).toBe(1);
  });

  it('has no close button without dismissible', () => {
    const el = render({ tone: 'warning', title: 'Aviso' }).nativeElement as HTMLElement;
    expect(el.querySelector('button')).toBeNull();
  });

  it('refuses a dismissible critical alert in dev', () => {
    expect(() => render({ tone: 'critical', title: 'Erro', dismissible: true })).toThrow(
      /critical/i,
    );
  });
});
