import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { translocoTesting } from '../../i18n/testing';
import { UnitPolicyPage } from './unit-policy.page';
import { UnitPolicyService, isValidNotice } from './unit-policy.service';

const policy = { unitId: 'u-1', selfBookingMode: 'AwaitingConfirmation', minNoticeHours: 24 };

async function mount(service: Partial<UnitPolicyService>) {
  TestBed.configureTestingModule({
    imports: [UnitPolicyPage, translocoTesting()],
    providers: [
      provideRouter([]),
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

async function type(
  fixture: { detectChanges(): void; whenStable(): Promise<unknown> },
  el: HTMLElement,
  value: string,
) {
  const input = el.querySelector<HTMLInputElement>('input[type="number"]')!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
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
    expect(el.querySelector<HTMLInputElement>('input[type="number"]')!.value).toBe('24');
    const radios = [...el.querySelectorAll<HTMLInputElement>('input[type="radio"]')];
    expect(radios.find((r) => r.checked)?.nextElementSibling?.textContent).toContain(
      'Aguarda confirmação da clínica',
    );
  });

  it('blocks saving above 168 hours, shows the message and sends nothing', async () => {
    const save = vi.fn();
    const { fixture, el } = await mount({ get: async () => ({ ok: true, data: policy }), save });
    await type(fixture, el, '200');
    expect(el.textContent).toContain('Use de 0 a 168 horas');
    expect(save).not.toHaveBeenCalled();
  });

  it('saves a valid policy and confirms it', async () => {
    const save = vi.fn(async () => ({ ok: true as const, data: policy }));
    const { fixture, el } = await mount({ get: async () => ({ ok: true, data: policy }), save });
    await type(fixture, el, '48');
    expect(save).toHaveBeenCalledWith('u-1', 'AwaitingConfirmation', 48);
    expect(el.textContent).toContain('Política salva.');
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
    const select = el.querySelector<HTMLSelectElement>('select')!;
    expect([...select.options].map((o) => o.textContent?.trim())).toEqual(['Centro', 'Praia']);

    select.value = 'u-2';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(get).toHaveBeenLastCalledWith('u-2');
    expect(el.querySelector<HTMLInputElement>('input[type="number"]')!.value).toBe('6');
    await type(fixture, el, '12');
    expect(save).toHaveBeenCalledWith('u-2', 'Confirmed', 12);
  });

  it('hides the selector when the admin has a single unit', async () => {
    const { el } = await mount({
      units: async () => [{ id: 'u-1', name: 'Centro' }],
      get: async () => ({ ok: true, data: policy }),
    });
    expect(el.querySelector('select')).toBeNull();
  });
});
