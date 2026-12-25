import { Directive, ElementRef, HostListener, afterNextRender, inject, input } from '@angular/core';
import { NgControl } from '@angular/forms';
import { MaskKind, applyMask } from './mask';

/** Input mask for cpf, cnpj, phone, cep and date (dd/mm/aaaa). Works on native inputs and on ion-input (via its native input). */
@Directive({ selector: '[appMask]' })
export class AppMask {
  readonly appMask = input.required<MaskKind>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly control = inject(NgControl, { optional: true, self: true });

  constructor() {
    afterNextRender(() => {
      this.host.setAttribute('inputmode', this.appMask() === 'phone' ? 'tel' : 'numeric');
      if (!this.host.hasAttribute('autocomplete')) this.host.setAttribute('autocomplete', 'off');
    });
  }

  @HostListener('input', ['$event'])
  onInput(event: Event): void {
    const target = event.target as HTMLInputElement | null;
    if (!target || typeof target.value !== 'string') return;
    const masked = applyMask(this.appMask(), target.value);
    if (masked !== target.value) target.value = masked;
    const host = this.host as HTMLElement & { value?: unknown };
    if ('value' in host && host !== (target as unknown) && host.value !== masked)
      host.value = masked;
    this.control?.control?.setValue(masked, { emitEvent: false });
  }

  @HostListener('ionInput', ['$event'])
  onIonInput(event: Event): void {
    const value = (event as CustomEvent<{ value?: string | null }>).detail?.value ?? '';
    const masked = applyMask(this.appMask(), value);
    if (masked === value) return;
    (this.host as HTMLElement & { value?: unknown }).value = masked;
    this.control?.control?.setValue(masked);
  }
}
