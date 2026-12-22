import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AppMask } from '../mask/mask.directive';
import { AppTextField } from './text-field.component';

@Component({
  imports: [AppTextField, AppMask],
  template: `
    <app-text-field
      [label]="label"
      [hint]="hint"
      [error]="error"
      [required]="required"
      [requiredLabel]="'obrigatorio'"
      [readonly]="readonly"
    >
      <input class="control" />
    </app-text-field>
    <app-text-field label="CPF"><input class="masked" appMask="cpf" /></app-text-field>
    <app-text-field label="UF" class="sel">
      <select class="select">
        <option value=""></option>
        <option value="SP">SP</option>
      </select>
    </app-text-field>
    <app-text-field
      label="Senha"
      class="pwd"
      [revealable]="true"
      revealLabel="Mostrar senha"
      concealLabel="Ocultar senha"
    >
      <input class="secret" type="password" />
    </app-text-field>
  `,
})
class Host {
  label = 'Nome';
  hint = '';
  error = '';
  required = false;
  readonly = false;
}

function render(patch: Partial<Host> = {}) {
  const fixture = TestBed.createComponent(Host);
  Object.assign(fixture.componentInstance, patch);
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement };
}

const box = (el: HTMLElement) => el.querySelector('.tf')!;

describe('AppTextField', () => {
  it('rests the label inside the box when empty and unfocused', () => {
    const { el } = render();
    expect(box(el).classList.contains('tf--floating')).toBe(false);
    expect(el.querySelector('.tf__box label')).not.toBeNull();
  });

  it('floats the label on focus and keeps it floating after blur with a value', () => {
    const { fixture, el } = render();
    const control = el.querySelector<HTMLInputElement>('.control')!;
    control.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
    fixture.detectChanges();
    expect(box(el).classList.contains('tf--floating')).toBe(true);

    control.value = 'Ana';
    control.dispatchEvent(new Event('input', { bubbles: true }));
    control.dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    fixture.detectChanges();
    expect(box(el).classList.contains('tf--floating')).toBe(true);

    control.value = '';
    control.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    expect(box(el).classList.contains('tf--floating')).toBe(false);
  });

  it('names the control by the real label and links the hint', () => {
    const { el } = render({ hint: 'Como no documento' });
    const control = el.querySelector('.control')!;
    const label = el.querySelector('label')!;
    expect(label.getAttribute('for')).toBe(control.id);
    expect(control.hasAttribute('aria-label')).toBe(false);
    expect(control.getAttribute('aria-describedby')).toContain(el.querySelector('.tf__hint')!.id);
  });

  it('shows the required marker with a text alternative', () => {
    const { el } = render({ required: true });
    expect(el.querySelector('.tf__required')).not.toBeNull();
    expect(el.textContent).toContain('obrigatorio');
    expect(el.querySelector('.control')!.getAttribute('aria-required')).toBe('true');
  });

  it('shows the error with icon and text and marks the control invalid', () => {
    const { el } = render({ error: 'Informe o nome.' });
    const err = el.querySelector('[role="alert"]')!;
    expect(err.querySelector('app-icon')).not.toBeNull();
    expect(err.textContent).toContain('Informe o nome.');
    expect(el.querySelector('.control')!.getAttribute('aria-invalid')).toBe('true');
    expect(box(el).classList.contains('tf--invalid')).toBe(true);
  });

  it('marks read-only controls', () => {
    const { el } = render({ readonly: true });
    expect(el.querySelector('.control')!.hasAttribute('readonly')).toBe(true);
  });

  it('keeps the mask working on the native input', () => {
    const { el } = render();
    const masked = el.querySelector<HTMLInputElement>('.masked')!;
    masked.value = '12345678900';
    masked.dispatchEvent(new Event('input', { bubbles: true }));
    expect(masked.value).toBe('123.456.789-00');
  });

  it('wraps a native select with the outlined style and floats on a chosen value', () => {
    const { fixture, el } = render();
    const field = el.querySelector('.sel .tf')!;
    expect(field.classList.contains('tf--select')).toBe(true);
    expect(field.classList.contains('tf--floating')).toBe(false);
    const select = el.querySelector<HTMLSelectElement>('.select')!;
    select.value = 'SP';
    select.dispatchEvent(new Event('change', { bubbles: true }));
    fixture.detectChanges();
    expect(field.classList.contains('tf--floating')).toBe(true);
    expect(select.id).toBe(el.querySelector('.sel label')!.getAttribute('for'));
  });

  it('toggles password visibility with an accessible pressed button', () => {
    const { fixture, el } = render();
    const control = el.querySelector<HTMLInputElement>('.secret')!;
    const button = el.querySelector<HTMLButtonElement>('.pwd .tf__reveal')!;
    expect(button.type).toBe('button');
    expect(button.getAttribute('aria-label')).toBe('Mostrar senha');
    expect(button.getAttribute('aria-pressed')).toBe('false');
    button.click();
    fixture.detectChanges();
    expect(control.type).toBe('text');
    expect(button.getAttribute('aria-label')).toBe('Ocultar senha');
    expect(button.getAttribute('aria-pressed')).toBe('true');
    button.click();
    fixture.detectChanges();
    expect(control.type).toBe('password');
  });

  it('has no reveal button unless asked', () => {
    const { el } = render();
    expect(el.querySelector('.sel .tf__reveal')).toBeNull();
  });
});
