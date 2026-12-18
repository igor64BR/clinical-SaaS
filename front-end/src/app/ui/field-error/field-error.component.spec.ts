import { TestBed } from '@angular/core/testing';
import { AppFieldError } from './field-error.component';

describe('AppFieldError', () => {
  it('shows an icon and the message below the field', () => {
    const fixture = TestBed.createComponent(AppFieldError);
    fixture.componentRef.setInput('message', 'Informe a senha.');
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('app-icon')).not.toBeNull();
    expect(el.textContent).toContain('Informe a senha.');
    expect(el.querySelector('[role="alert"]')).not.toBeNull();
  });
});
