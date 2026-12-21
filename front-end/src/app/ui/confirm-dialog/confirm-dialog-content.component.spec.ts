import { TestBed } from '@angular/core/testing';
import { AppConfirmDialogContent } from './confirm-dialog-content.component';

function render() {
  const fixture = TestBed.createComponent(AppConfirmDialogContent);
  fixture.componentRef.setInput('options', {
    title: 'Desativar Unidade Centro?',
    consequence: 'A unidade some da agenda.',
    confirmLabel: 'Desativar',
    cancelLabel: 'Cancelar',
  });
  fixture.detectChanges();
  return fixture;
}

describe('AppConfirmDialogContent', () => {
  it('shows the title (verb + object) and the consequence', () => {
    const el = render().nativeElement as HTMLElement;
    expect(el.querySelector('h2')?.textContent).toContain('Desativar Unidade Centro?');
    expect(el.textContent).toContain('A unidade some da agenda.');
  });

  it('puts initial focus on cancel, never on the destructive button', () => {
    const fixture = render();
    const el = fixture.nativeElement as HTMLElement;
    document.body.append(el);
    fixture.componentInstance.focusCancel();
    expect(document.activeElement?.textContent?.trim()).toBe('Cancelar');
    el.remove();
  });

  it('keeps cancel first in DOM order and marks confirm as critical', () => {
    const buttons = (render().nativeElement as HTMLElement).querySelectorAll('button');
    expect(buttons[0].textContent).toContain('Cancelar');
    expect(buttons[1].className).toContain('confirm');
    expect(buttons[1].hasAttribute('autofocus')).toBe(false);
  });

  it('emits the decision', () => {
    const fixture = render();
    const seen: boolean[] = [];
    fixture.componentInstance.decided.subscribe((v) => seen.push(v));
    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');
    buttons[0].click();
    buttons[1].click();
    expect(seen).toEqual([false, true]);
  });
});
