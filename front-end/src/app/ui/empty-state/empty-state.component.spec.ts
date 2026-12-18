import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import { AppEmptyState } from './empty-state.component';

function render(inputs: Record<string, unknown>) {
  TestBed.configureTestingModule({ imports: [translocoTesting()] });
  const fixture = TestBed.createComponent(AppEmptyState);
  for (const [key, value] of Object.entries(inputs)) {
    fixture.componentRef.setInput(key, value);
  }
  fixture.detectChanges();
  return fixture;
}

describe('AppEmptyState', () => {
  it('shows icon, title and description', () => {
    const el = render({ title: 'Nenhuma unidade', description: 'Crie a primeira.' })
      .nativeElement as HTMLElement;
    expect(el.querySelector('app-icon')).not.toBeNull();
    expect(el.querySelector('h2')?.textContent).toContain('Nenhuma unidade');
    expect(el.textContent).toContain('Crie a primeira.');
  });

  it('has no action button without actionLabel', () => {
    const el = render({ title: 'Vazio' }).nativeElement as HTMLElement;
    expect(el.querySelector('ion-button')).toBeNull();
  });

  it('emits action when the button is clicked', () => {
    const fixture = render({ title: 'Vazio', actionLabel: 'Nova unidade' });
    const emitted: unknown[] = [];
    fixture.componentInstance.action.subscribe(() => emitted.push(true));
    const button = (fixture.nativeElement as HTMLElement).querySelector(
      'ion-button',
    ) as HTMLElement;
    expect(button.textContent).toContain('Nova unidade');
    button.click();
    expect(emitted).toHaveLength(1);
  });
});
