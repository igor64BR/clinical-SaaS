import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { availability, selfAppointment } from '../../../testing/msw/patient-scheduling';
import { translocoTesting } from '../../i18n/testing';
import { PatientSchedulingService, type SelfResult } from './patient-scheduling.service';
import { RescheduleAppointmentPage } from './reschedule-appointment.page';

const ok = <T>(data: T): SelfResult<T> => ({ ok: true, data });
const slot = new Date(Date.now() + 5 * 86_400_000).toISOString();
const later = new Date(Date.now() + 9 * 86_400_000);
const mine = selfAppointment({
  startsAt: later.toISOString(),
  endsAt: later.toISOString(),
  changeableUntil: new Date(later.getTime() - 86_400_000).toISOString(),
});

async function mount(service: Partial<PatientSchedulingService>) {
  TestBed.configureTestingModule({
    imports: [RescheduleAppointmentPage, translocoTesting()],
    providers: [
      provideRouter([]),
      {
        provide: PatientSchedulingService,
        useValue: {
          appointments: async () => ok([mine]),
          options: async () => ok([]),
          availability: async () => ok(availability(slot)),
          ...service,
        },
      },
    ],
  });
  const fixture = TestBed.createComponent(RescheduleAppointmentPage);
  fixture.componentRef.setInput('id', 'a-1');
  fixture.detectChanges();
  const settle = async () => {
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
  };
  await settle();
  return { el: fixture.nativeElement as HTMLElement, settle };
}

const click = (el: HTMLElement, selector: string, text: string) =>
  [...el.querySelectorAll<HTMLElement>(selector)]
    .find((n) => n.textContent?.includes(text))!
    .click();

describe('RescheduleAppointmentPage', () => {
  it('tells the payment follows the appointment and keeps the same service', async () => {
    const { el } = await mount({});
    expect(el.textContent).toContain('O pagamento da consulta acompanha o novo horário.');
    expect(el.textContent).toContain('Limpeza');
  });

  it('reschedules to the chosen free slot and returns to the list', async () => {
    const reschedule = vi.fn(async () => ok(mine));
    const { el, settle } = await mount({ reschedule });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    await settle();
    el.querySelector<HTMLButtonElement>('app-slot-picker ul button')!.click();
    await settle();
    click(el, 'ion-button', 'Remarcar');
    await settle();
    expect(reschedule).toHaveBeenCalledWith('a-1', slot);
    expect(navigate).toHaveBeenCalledWith('/app/minhas-consultas', expect.anything());
  });

  it('on 422 self-service-notice swaps the form for the warning', async () => {
    const reschedule = vi.fn(
      async (): Promise<SelfResult<never>> => ({
        ok: false,
        status: 422,
        code: 'self-service-notice',
      }),
    );
    const { el, settle } = await mount({ reschedule });
    await settle();
    el.querySelector<HTMLButtonElement>('app-slot-picker ul button')!.click();
    await settle();
    click(el, 'ion-button', 'Remarcar');
    await settle();
    expect(el.textContent).toContain('Fora do prazo para mudar pelo app');
    expect(el.querySelector('app-slot-picker')).toBeNull();
  });

  it('on 409 warns and keeps the picker for another time', async () => {
    const reschedule = vi.fn(
      async (): Promise<SelfResult<never>> => ({ ok: false, status: 409, code: 'slot_taken' }),
    );
    const { el, settle } = await mount({ reschedule });
    await settle();
    el.querySelector<HTMLButtonElement>('app-slot-picker ul button')!.click();
    await settle();
    click(el, 'ion-button', 'Remarcar');
    await settle();
    expect(el.textContent).toContain('Esse horário acabou de ser ocupado');
    expect(el.querySelector('app-slot-picker')).not.toBeNull();
  });
});
