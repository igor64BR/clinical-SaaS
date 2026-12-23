import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import type { MarkView } from './dentistry-rules';
import { VoidEntryDialog } from './void-entry-dialog.component';

const mark: MarkView = {
  key: 'e-1',
  tooth: 36,
  faces: ['O', 'D'],
  kind: 'condition',
  code: 'caries',
  name: 'Cárie',
  abbr: 'Cár',
  tone: 'critical',
  state: 'saved',
  status: null,
  recordedAt: '2026-03-12T13:00:00Z',
  author: 'Dr. Ana',
  planItemId: null,
};

function mount(inputs: Record<string, unknown> = {}) {
  TestBed.configureTestingModule({ imports: [translocoTesting()] });
  const fixture = TestBed.createComponent(VoidEntryDialog);
  fixture.componentRef.setInput('mark', mark);
  fixture.componentRef.setInput('zone', 'America/Sao_Paulo');
  for (const [key, value] of Object.entries(inputs)) fixture.componentRef.setInput(key, value);
  fixture.detectChanges();
  const el = fixture.nativeElement as HTMLElement;
  const confirm = () => el.querySelector<HTMLButtonElement>('.btn--confirm')!;
  const type = (value: string) => {
    const area = el.querySelector('textarea')!;
    area.value = value;
    area.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };
  return { fixture, el, confirm, type };
}

describe('VoidEntryDialog', () => {
  it('describes the entry and what voiding does', () => {
    const { el } = mount();
    expect(el.textContent).toContain('Anular lançamento?');
    expect(el.textContent).toContain('Cárie no dente 36, faces O-D');
    expect(el.textContent).toContain('Não dá para desfazer');
    expect(el.textContent).not.toContain('plano de tratamento');
  });

  it('warns that the plan item goes back to pending', () => {
    const { el } = mount({ mark: { ...mark, planItemId: 'pi-1' } });
    expect(el.textContent).toContain('O item do plano de tratamento volta para pendente.');
  });

  it('keeps Anular disabled until the reason has 5 characters after trim', () => {
    const { confirm, type, el } = mount();
    expect(confirm().disabled).toBe(true);
    type('  erro  ');
    expect(confirm().disabled).toBe(true);
    expect(el.textContent).toContain('4/300');
    type('Dente errado');
    expect(confirm().disabled).toBe(false);
  });

  it('emits the trimmed reason on confirm and nothing on cancel', () => {
    const { fixture, confirm, type, el } = mount();
    const reasons: string[] = [];
    let cancelled = 0;
    fixture.componentInstance.confirmed.subscribe((r) => reasons.push(r));
    fixture.componentInstance.cancelled.subscribe(() => cancelled++);
    type('  Dente errado ');
    confirm().click();
    el.querySelector<HTMLButtonElement>('.btn--cancel')!.click();
    expect(reasons).toEqual(['Dente errado']);
    expect(cancelled).toBe(1);
  });

  it('shows the field error and the retry label', () => {
    const reason = mount({ error: 'reason' });
    expect(reason.el.querySelector('[role=alert]')!.textContent).toContain('de 5 a 300');
    expect(reason.el.querySelector('textarea')!.getAttribute('aria-invalid')).toBe('true');
    TestBed.resetTestingModule();
    const network = mount({ error: 'network' });
    expect(network.confirm().textContent).toContain('Tentar de novo');
  });

  it('blocks a second confirm while busy', () => {
    const { confirm, type, fixture } = mount();
    type('Dente errado');
    fixture.componentRef.setInput('busy', true);
    fixture.detectChanges();
    expect(confirm().disabled).toBe(true);
  });
});
