import { Component, CUSTOM_ELEMENTS_SCHEMA } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AppField } from './field.component';

@Component({
  imports: [AppField],
  template: `
    <app-field
      [label]="label"
      [hint]="hint"
      [error]="error"
      [required]="required"
      [requiredLabel]="'obrigatorio'"
      [readonly]="readonly"
    >
      <input class="control" />
    </app-field>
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
  return fixture.nativeElement as HTMLElement;
}

describe('AppField', () => {
  it('puts the label above the control', () => {
    const el = render();
    const label = el.querySelector('label')!;
    const control = el.querySelector('.control')!;
    expect(label.textContent).toContain('Nome');
    expect(label.compareDocumentPosition(control) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('names the control and links the hint', () => {
    const el = render({ hint: 'Como no documento' });
    const control = el.querySelector('.control')!;
    expect(control.getAttribute('aria-label')).toBe('Nome');
    const hintId = el.querySelector('.field__hint')!.id;
    expect(control.getAttribute('aria-describedby')).toContain(hintId);
  });

  it('shows the required marker with a text alternative', () => {
    const el = render({ required: true });
    expect(el.querySelector('.field__required')).not.toBeNull();
    expect(el.textContent).toContain('obrigatorio');
    expect(el.querySelector('.control')!.getAttribute('aria-required')).toBe('true');
  });

  it('shows the error with icon and text and marks the control invalid', () => {
    const el = render({ error: 'Informe o nome.' });
    const err = el.querySelector('[role="alert"]')!;
    expect(err.querySelector('app-icon')).not.toBeNull();
    expect(err.textContent).toContain('Informe o nome.');
    expect(el.querySelector('.control')!.getAttribute('aria-invalid')).toBe('true');
  });

  it('marks read-only controls', () => {
    const el = render({ readonly: true });
    expect(el.querySelector('.control')!.hasAttribute('readonly')).toBe(true);
  });

  it('names an ion-select by its host, not by the hidden aux input', () => {
    @Component({
      imports: [AppField],
      template: `
        <app-field label="Serviço">
          <ion-select class="sel"><input type="hidden" class="aux" /></ion-select>
        </app-field>
      `,
      schemas: [CUSTOM_ELEMENTS_SCHEMA],
    })
    class SelectHost {}
    const fixture = TestBed.createComponent(SelectHost);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.sel')!.getAttribute('aria-label')).toBe('Serviço');
    expect(el.querySelector('.aux')!.hasAttribute('aria-label')).toBe(false);
  });
});
