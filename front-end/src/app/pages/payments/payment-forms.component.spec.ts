import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import { RefundForm, RegisterPaymentForm } from './payment-forms.component';

function setup<T>(type: new () => T, inputs: Record<string, unknown>) {
  TestBed.configureTestingModule({ imports: [translocoTesting()] });
  const fixture = TestBed.createComponent(type);
  for (const [k, v] of Object.entries(inputs)) fixture.componentRef.setInput(k, v);
  fixture.detectChanges();
  const el = fixture.nativeElement as HTMLElement;
  const type_ = (selector: string, value: string) => {
    const field = el.querySelector<HTMLInputElement>(selector)!;
    field.value = value;
    field.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    return field;
  };
  return { fixture, el, type: type_, component: fixture.componentInstance };
}

const button = (el: HTMLElement, text: string) =>
  [...el.querySelectorAll<HTMLElement>('ion-button')].find((b) => b.textContent?.includes(text)) as
    | (HTMLElement & { disabled?: boolean })
    | undefined;

describe('RegisterPaymentForm', () => {
  it('defaults the amount to the balance, masks typing and sends cents', () => {
    const { el, type, component } = setup(RegisterPaymentForm, { balanceCents: 15000 });
    const sent: unknown[] = [];
    component.submitted.subscribe((v) => sent.push(v));
    expect(el.querySelector<HTMLInputElement>('input[name=amount]')!.value).toBe('150,00');
    expect(type('input[name=amount]', '5000').value).toBe('50,00');
    el.querySelector('[data-value=pix_offline]')!.dispatchEvent(new Event('click'));
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    expect(sent).toEqual([
      { method: 'pix_offline', amountCents: 5000, receiptReference: null, note: null },
    ]);
  });

  it('keeps typed data and shows the pt-BR error at the amount on a 422', () => {
    const { fixture, el, type } = setup(RegisterPaymentForm, { balanceCents: 15000 });
    type('input[name=amount]', '30000');
    type('input[name=receipt]', 'R-1');
    fixture.componentRef.setInput('error', 'payments.errors.exceedsBalance');
    fixture.detectChanges();
    expect(el.textContent).toContain('O valor é maior que o saldo da consulta.');
    expect(el.querySelector<HTMLInputElement>('input[name=amount]')!.value).toBe('300,00');
    expect(el.querySelector<HTMLInputElement>('input[name=receipt]')!.value).toBe('R-1');
  });

  it('drops the stale server error once the amount is edited', () => {
    const { fixture, el, type } = setup(RegisterPaymentForm, { balanceCents: 15000 });
    type('input[name=amount]', '30000');
    fixture.componentRef.setInput('error', 'payments.errors.exceedsBalance');
    fixture.detectChanges();
    expect(el.textContent).toContain('O valor é maior que o saldo da consulta.');
    type('input[name=amount]', '5000');
    expect(el.textContent).not.toContain('O valor é maior que o saldo da consulta.');
  });

  it('blocks a zero amount', () => {
    const { el, type, component } = setup(RegisterPaymentForm, { balanceCents: 15000 });
    const sent: unknown[] = [];
    component.submitted.subscribe((v) => sent.push(v));
    type('input[name=amount]', '');
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    expect(sent).toEqual([]);
  });
});

describe('RefundForm', () => {
  it('needs a reason: confirm disabled and field error until filled', () => {
    const { fixture, el, type } = setup(RefundForm, { refundableCents: 5000, method: 'cash' });
    expect(
      button(el, 'Estornar')!.hasAttribute('disabled') || button(el, 'Estornar')!.disabled,
    ).toBeTruthy();
    const reason = el.querySelector<HTMLTextAreaElement>('textarea[name=reason]')!;
    reason.dispatchEvent(new Event('blur'));
    fixture.detectChanges();
    expect(el.textContent).toContain('Informe o motivo do estorno.');
    type('textarea[name=reason]', 'Cobrança duplicada');
    expect(el.textContent).not.toContain('Informe o motivo do estorno.');
  });

  it('asks for confirmation before emitting', () => {
    const { fixture, el, type, component } = setup(RefundForm, {
      refundableCents: 5000,
      method: 'cash',
    });
    const sent: unknown[] = [];
    component.submitted.subscribe((v) => sent.push(v));
    expect(el.querySelector<HTMLInputElement>('input[name=amount]')!.value).toBe('50,00');
    type('textarea[name=reason]', ' Cobrança duplicada ');
    el.querySelector('form')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
    expect(sent).toEqual([]);
    expect(el.textContent).toContain('Confirmar estorno?');
    button(el, 'Confirmar estorno')!.click();
    expect(sent).toEqual([{ amountCents: 5000, reason: 'Cobrança duplicada' }]);
  });
});
