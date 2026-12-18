import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import { AppErrorState } from './error-state.component';

function render(inputs: Record<string, unknown> = {}) {
  TestBed.configureTestingModule({ imports: [translocoTesting()] });
  const fixture = TestBed.createComponent(AppErrorState);
  for (const [key, value] of Object.entries(inputs)) {
    fixture.componentRef.setInput(key, value);
  }
  fixture.detectChanges();
  return fixture;
}

describe('AppErrorState', () => {
  it('uses the pt-BR default title and message from the dictionary', () => {
    const el = render().nativeElement as HTMLElement;
    expect(el.querySelector('h2')?.textContent?.trim()).toBe('Algo deu errado');
    expect(el.textContent).toContain('Não foi possível carregar');
  });

  it('is announced to assistive tech as an alert', () => {
    const el = render().nativeElement as HTMLElement;
    expect(el.querySelector('[role="alert"]')).not.toBeNull();
  });

  it('shows the retry button and emits retry', () => {
    const fixture = render({ retryable: true });
    const emitted: unknown[] = [];
    fixture.componentInstance.retry.subscribe(() => emitted.push(true));
    const button = (fixture.nativeElement as HTMLElement).querySelector(
      'ion-button',
    ) as HTMLElement;
    expect(button.textContent).toContain('Tentar de novo');
    button.click();
    expect(emitted).toHaveLength(1);
  });

  it('hides retry when not retryable', () => {
    const el = render({ retryable: false }).nativeElement as HTMLElement;
    expect(el.querySelector('ion-button')).toBeNull();
  });
});
