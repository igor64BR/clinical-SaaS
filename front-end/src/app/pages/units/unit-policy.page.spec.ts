import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Viewport } from '../../core/navigation/viewport';
import { provideRouter } from '@angular/router';
import { translocoTesting } from '../../i18n/testing';
import { UnitPolicyPage } from './unit-policy.page';
import { UnitPolicyService, isValidNotice } from './unit-policy.service';

const policy = { unitId: 'u-1', selfBookingMode: 'AwaitingConfirmation', minNoticeHours: 24 };

async function mount(service: Partial<UnitPolicyService>, desktop = true) {
  TestBed.configureTestingModule({
    imports: [UnitPolicyPage, translocoTesting()],
    providers: [
      provideRouter([]),
      { provide: Viewport, useValue: { desktop: signal(desktop) } },
      { provide: UnitPolicyService, useValue: { units: async () => [], ...service } },
    ],
  });
  const fixture = TestBed.createComponent(UnitPolicyPage);
  fixture.componentRef.setInput('id', 'u-1');
  fixture.detectChanges();
  await fixture.whenStable();
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement };
}

function amountInput(el: HTMLElement) {
  return el.querySelector<HTMLInputElement>('app-duration-field input[type="number"]')!;
}

function unitSelect(el: HTMLElement) {
  return el.querySelector<HTMLSelectElement>('app-duration-field select')!;
}

async function type(
  fixture: { detectChanges(): void; whenStable(): Promise<unknown> },
  el: HTMLElement,
  value: string,
) {
  const input = amountInput(el);
  input.value = value;
  input.dispatchEvent(new Event('change'));
  el.querySelector('form')!.dispatchEvent(new Event('submit'));
  await fixture.whenStable();
  fixture.detectChanges();
}

describe('isValidNotice', () => {
  it.each([0, 24, 168])('accepts %i', (n) => expect(isValidNotice(n)).toBe(true));
  it.each([-1, 169, 200, 1.5, NaN])('rejects %s', (n) => expect(isValidNotice(n)).toBe(false));
});

describe('UnitPolicyPage', () => {
  it('loads the saved policy into the form', async () => {
    const { el } = await mount({ get: async () => ({ ok: true, data: policy }) });
    expect(amountInput(el).value).toBe('1');
    expect(unitSelect(el).value).toBe('days');
    const radios = [...el.querySelectorAll<HTMLInputElement>('input[type="radio"]')];
    expect(radios.find((r) => r.checked)?.nextElementSibling?.textContent).toContain(
      'Aguarda confirmação da clínica',
    );
  });

  it('keeps a typed amount inside 0 to 168 hours', async () => {
    const save = vi.fn(async () => ({ ok: true as const, data: policy }));
    const { fixture, el } = await mount({ get: async () => ({ ok: true, data: policy }), save });
    unitSelect(el).value = 'hours';
    unitSelect(el).dispatchEvent(new Event('change'));
    fixture.detectChanges();
    await type(fixture, el, '200');
    expect(amountInput(el).value).toBe('168');
    expect(save).toHaveBeenCalledWith('u-1', 'AwaitingConfirmation', 168);
  });

  it('saves days as hours', async () => {
    const save = vi.fn(async () => ({ ok: true as const, data: policy }));
    const { fixture, el } = await mount({ get: async () => ({ ok: true, data: policy }), save });
    await type(fixture, el, '2');
    expect(save).toHaveBeenCalledWith('u-1', 'AwaitingConfirmation', 48);
  });

  it('offers rollers instead of a typed field on phones', async () => {
    const { el } = await mount({ get: async () => ({ ok: true, data: policy }) }, false);
    expect(amountInput(el)).toBeNull();
    const cols = el.querySelectorAll('app-duration-field [role="listbox"]');
    expect(cols).toHaveLength(2);
    expect(cols[0].querySelectorAll('[role="option"]')).toHaveLength(8);
    expect(cols[1].querySelector('[aria-selected="true"]')?.textContent?.trim()).toBe('dias');
  });

  it('saves a valid policy and confirms it', async () => {
    const save = vi.fn(async () => ({ ok: true as const, data: policy }));
    const { fixture, el } = await mount({ get: async () => ({ ok: true, data: policy }), save });
    unitSelect(el).value = 'hours';
    unitSelect(el).dispatchEvent(new Event('change'));
    fixture.detectChanges();
    await type(fixture, el, '36');
    expect(save).toHaveBeenCalledWith('u-1', 'AwaitingConfirmation', 36);
    expect(el.textContent).toContain('Política salva.');
  });

  it('puts Save in the action bar, wired to the form', async () => {
    const { el } = await mount({ get: async () => ({ ok: true, data: policy }) });
    const form = el.querySelector('form')!;
    const button = el.querySelector('app-action-bar ion-button[type="submit"]');
    expect(button?.getAttribute('form')).toBe(form.id);
    expect(form.querySelector('ion-button')).toBeNull();
  });

  it('shows the error state when the policy cannot be read', async () => {
    const { el } = await mount({ get: async () => ({ ok: false, status: 500, errors: {} }) });
    expect(el.querySelector('app-error-state')).not.toBeNull();
  });

  it('lists the units of the admin and loads and saves the one picked', async () => {
    const other = { unitId: 'u-2', selfBookingMode: 'Confirmed', minNoticeHours: 6 };
    const get = vi.fn(async (id: string) => ({
      ok: true as const,
      data: id === 'u-2' ? other : policy,
    }));
    const save = vi.fn(async () => ({ ok: true as const, data: other }));
    const { fixture, el } = await mount({
      units: async () => [
        { id: 'u-1', name: 'Centro' },
        { id: 'u-2', name: 'Praia' },
      ],
      get,
      save,
    });
    const select = el.querySelector<HTMLSelectElement>('.unit-select select')!;
    expect([...select.options].map((o) => o.textContent?.trim())).toEqual(['Centro', 'Praia']);

    select.value = 'u-2';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(get).toHaveBeenLastCalledWith('u-2');
    expect(amountInput(el).value).toBe('6');
    await type(fixture, el, '12');
    expect(save).toHaveBeenCalledWith('u-2', 'Confirmed', 12);
  });

  it('hides the selector when the admin has a single unit', async () => {
    const { el } = await mount({
      units: async () => [{ id: 'u-1', name: 'Centro' }],
      get: async () => ({ ok: true, data: policy }),
    });
    expect(el.querySelector('.unit-select')).toBeNull();
  });
});
