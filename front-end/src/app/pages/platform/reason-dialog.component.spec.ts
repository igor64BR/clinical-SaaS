import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import { ReasonDialog } from './reason-dialog.component';

function render(inputs: Record<string, unknown> = {}) {
  TestBed.configureTestingModule({ imports: [translocoTesting()] });
  const fixture = TestBed.createComponent(ReasonDialog);
  const base = {
    title: 'Suspender Clínica?',
    consequence: 'Ninguém da organização entra até reativar. Dados ficam guardados.',
    label: 'Motivo',
    confirmLabel: 'Suspender',
    ...inputs,
  };
  for (const [key, value] of Object.entries(base)) fixture.componentRef.setInput(key, value);
  fixture.detectChanges();
  const el = fixture.nativeElement as HTMLElement;
  const type = (text: string) => {
    const area = el.querySelector('textarea') as HTMLTextAreaElement;
    area.value = text;
    area.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };
  const confirm = () => el.querySelector<HTMLButtonElement>('.btn:last-child')!;
  return { fixture, el, type, confirm };
}

describe('ReasonDialog', () => {
  it('shows the consequence and keeps the destructive button off until the reason is valid', () => {
    const { el, type, confirm } = render();
    expect(el.textContent).toContain('Ninguém da organização entra até reativar');
    expect(confirm().disabled).toBe(true);
    type('curto');
    expect(confirm().disabled).toBe(true);
    expect(el.textContent).toContain('Faltam 5 caracteres');
    type('   123456789   ');
    expect(confirm().disabled).toBe(true);
    type('Inadimplência há 60 dias');
    expect(confirm().disabled).toBe(false);
  });

  it('emits the trimmed reason only when valid', () => {
    const { fixture, type, confirm } = render();
    const seen: string[] = [];
    fixture.componentInstance.confirmed.subscribe((r) => seen.push(r));
    type('curto');
    confirm().click();
    type('  Inadimplência há 60 dias  ');
    confirm().click();
    expect(seen).toEqual(['Inadimplência há 60 dias']);
  });

  it('keeps the text and offers a retry after a failure', () => {
    const { fixture, el, type, confirm } = render();
    type('Inadimplência há 60 dias');
    fixture.componentRef.setInput('error', 'failed');
    fixture.detectChanges();
    expect((el.querySelector('textarea') as HTMLTextAreaElement).value).toBe(
      'Inadimplência há 60 dias',
    );
    expect(confirm().textContent).toContain('Tentar de novo');
    expect(el.querySelector('[role="alert"]')).not.toBeNull();
  });

  it('emits cancelled from the first button', () => {
    const { fixture, el } = render();
    let cancelled = 0;
    fixture.componentInstance.cancelled.subscribe(() => cancelled++);
    el.querySelector<HTMLButtonElement>('.btn--cancel')!.click();
    expect(cancelled).toBe(1);
  });
});
