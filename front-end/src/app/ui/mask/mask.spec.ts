import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { AppMask } from './mask.directive';
import { applyMask } from './mask';

describe('applyMask', () => {
  it('formats cpf progressively and caps at 11 digits', () => {
    expect(applyMask('cpf', '123')).toBe('123');
    expect(applyMask('cpf', '1234')).toBe('123.4');
    expect(applyMask('cpf', '12345678901')).toBe('123.456.789-01');
    expect(applyMask('cpf', '123456789012345')).toBe('123.456.789-01');
  });

  it('formats cep', () => {
    expect(applyMask('cep', '12345678')).toBe('12345-678');
    expect(applyMask('cep', '123')).toBe('123');
  });

  it('formats landline and mobile phones', () => {
    expect(applyMask('phone', '1112345678')).toBe('(11) 1234-5678');
    expect(applyMask('phone', '11912345678')).toBe('(11) 91234-5678');
    expect(applyMask('phone', '1')).toBe('(1');
    expect(applyMask('phone', '')).toBe('');
  });

  it('drops non-digits', () => {
    expect(applyMask('cpf', 'abc123.456')).toBe('123.456');
  });
});

@Component({
  imports: [ReactiveFormsModule, AppMask],
  template: `<input appMask="cpf" [formControl]="control" />`,
})
class Host {
  control = new FormControl('');
}

describe('AppMask directive', () => {
  it('masks typed input, updates the control and sets a numeric keyboard', () => {
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    input.value = '12345678901';
    input.dispatchEvent(new Event('input'));
    expect(input.value).toBe('123.456.789-01');
    expect(fixture.componentInstance.control.value).toBe('123.456.789-01');
    expect(input.getAttribute('inputmode')).toBe('numeric');
  });
});

describe('applyMask date', () => {
  it('formats dd/mm/aaaa progressively and caps at 8 digits', () => {
    expect(applyMask('date', '0')).toBe('0');
    expect(applyMask('date', '051')).toBe('05/1');
    expect(applyMask('date', '05102010')).toBe('05/10/2010');
    expect(applyMask('date', '05/10/20109')).toBe('05/10/2010');
  });
});

describe('applyMask cnpj', () => {
  it('formats 00.000.000/0000-00 progressively and caps at 14 digits', () => {
    expect(applyMask('cnpj', '11')).toBe('11');
    expect(applyMask('cnpj', '112223')).toBe('11.222.3');
    expect(applyMask('cnpj', '11222333000181')).toBe('11.222.333/0001-81');
    expect(applyMask('cnpj', '112223330001819')).toBe('11.222.333/0001-81');
  });
});
