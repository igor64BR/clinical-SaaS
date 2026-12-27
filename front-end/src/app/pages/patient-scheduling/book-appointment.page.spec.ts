import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { SelfUnitOption } from '../../api/generated/types.gen';
import { translocoTesting } from '../../i18n/testing';
import { availability, selfAppointment } from '../../../testing/msw/patient-scheduling';
import { BookAppointmentPage } from './book-appointment.page';
import { PatientSchedulingService, type SelfResult } from './patient-scheduling.service';

const units: SelfUnitOption[] = [
  {
    id: 'u-1',
    name: 'Centro',
    timeZone: 'America/Sao_Paulo',
    services: [
      {
        id: 's-1',
        name: 'Limpeza',
        durationMinutes: 30,
        clinicians: [{ id: 'c-1', name: 'Dra. Bia' }],
      },
      {
        id: 's-2',
        name: 'Restauração',
        durationMinutes: 60,
        clinicians: [{ id: 'c-1', name: 'Dra. Bia' }],
      },
    ],
  },
];
const ok = <T>(data: T): SelfResult<T> => ({ ok: true, data });
const slot = new Date(Date.now() + 3 * 86_400_000);

async function mount(service: Partial<PatientSchedulingService>) {
  TestBed.configureTestingModule({
    imports: [BookAppointmentPage, translocoTesting()],
    providers: [
      provideRouter([]),
      {
        provide: PatientSchedulingService,
        useValue: {
          availability: async () => ok(availability(slot.toISOString())),
          ...service,
        },
      },
    ],
  });
  const fixture = TestBed.createComponent(BookAppointmentPage);
  fixture.detectChanges();
  const settle = async () => {
    await fixture.whenStable();
    fixture.detectChanges();
  };
  await settle();
  return { fixture, el: fixture.nativeElement as HTMLElement, settle };
}

const click = (el: HTMLElement, selector: string, text: string) =>
  [...el.querySelectorAll<HTMLElement>(selector)]
    .find((n) => n.textContent?.includes(text))!
    .click();

describe('BookAppointmentPage', () => {
  it('walks service, then jumps over single unit and clinician to the day and slots', async () => {
    const { el, settle } = await mount({ options: async () => ok(units) });
    expect(el.textContent).toContain('Passo 1 de 5');
    click(el, 'button', 'Limpeza');
    await settle();
    expect(el.textContent).toContain('Passo 4 de 5');
    expect(el.querySelector('app-slot-picker')).not.toBeNull();
  });

  it('reviews, books and says the clinic will confirm', async () => {
    const book = vi.fn(async () => ok(selfAppointment({ status: 'AwaitingConfirmation' })));
    const { el, settle, fixture } = await mount({ options: async () => ok(units), book });
    click(el, 'button', 'Limpeza');
    await settle();
    await settle();
    el.querySelector<HTMLButtonElement>('app-slot-picker ul button')!.click();
    await settle();
    click(el, 'ion-button', 'Revisar');
    await settle();
    expect(el.textContent).toContain('Confira antes de confirmar');
    click(el, 'ion-button', 'Confirmar consulta');
    await settle();
    expect(book).toHaveBeenCalledWith(
      expect.objectContaining({ unitId: 'u-1', clinicianId: 'c-1', serviceId: 's-1' }),
    );
    expect(el.textContent).toContain('A clínica vai confirmar o horário');
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('on 409 warns, drops the choice and returns to the reloaded slots', async () => {
    const availabilityMock = vi.fn(async () => ok(availability(slot.toISOString())));
    const book = vi.fn(
      async (): Promise<SelfResult<never>> => ({ ok: false, status: 409, code: 'slot_taken' }),
    );
    const { el, settle } = await mount({
      options: async () => ok(units),
      book,
      availability: availabilityMock,
    });
    click(el, 'button', 'Limpeza');
    await settle();
    await settle();
    el.querySelector<HTMLButtonElement>('app-slot-picker ul button')!.click();
    await settle();
    click(el, 'ion-button', 'Revisar');
    await settle();
    const before = availabilityMock.mock.calls.length;
    click(el, 'ion-button', 'Confirmar consulta');
    await settle();
    await settle();
    expect(el.textContent).toContain('Esse horário acabou de ser ocupado');
    expect(availabilityMock.mock.calls.length).toBeGreaterThan(before);
    expect(el.textContent).toContain('Passo 4 de 5');
  });

  it('explains when the account has no linked record', async () => {
    const { el } = await mount({ options: async () => ({ ok: false, status: 403, code: null }) });
    expect(el.textContent).toContain('Seu cadastro ainda não foi vinculado');
  });
});
