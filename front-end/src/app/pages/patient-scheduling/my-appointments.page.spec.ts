import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { translocoTesting } from '../../i18n/testing';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { MyAppointmentsPage } from './my-appointments.page';
import { selfAppointment } from '../../../testing/msw/patient-scheduling';
import { PatientSchedulingService, type SelfResult } from './patient-scheduling.service';

const FUTURE = new Date(Date.now() + 5 * 86_400_000).toISOString();
const SOON = new Date(Date.now() + 3 * 3_600_000).toISOString();
const upcoming = (over = {}) =>
  selfAppointment({
    startsAt: FUTURE,
    endsAt: new Date(Date.parse(FUTURE) + 1_800_000).toISOString(),
    changeableUntil: new Date(Date.parse(FUTURE) - 86_400_000).toISOString(),
    ...over,
  });

async function mount(service: Partial<PatientSchedulingService>, confirm = true) {
  TestBed.configureTestingModule({
    imports: [MyAppointmentsPage, translocoTesting()],
    providers: [
      provideRouter([]),
      { provide: PatientSchedulingService, useValue: service },
      { provide: ConfirmDialogService, useValue: { confirm: async () => confirm } },
    ],
  });
  const fixture = TestBed.createComponent(MyAppointmentsPage);
  fixture.detectChanges();
  await fixture.whenStable();
  // The page awaits two calls: let their promises settle before the next render.
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement };
}

const ok = <T>(data: T): SelfResult<T> => ({ ok: true, data });
const fail = (status: number, code: string | null = null): SelfResult<never> => ({
  ok: false,
  status,
  code,
});
const button = (el: HTMLElement, label: string) =>
  [...el.querySelectorAll('ion-button')].find((b) => b.textContent?.includes(label)) as
    | HTMLElement
    | undefined;

describe('MyAppointmentsPage', () => {
  it('shows the empty state with the new appointment action', async () => {
    const { el } = await mount({ appointments: async () => ok([]), options: async () => ok([]) });
    expect(el.textContent).toContain('Você ainda não tem consultas');
    expect(el.querySelector('app-empty-state')).not.toBeNull();
  });

  it('asks the patient to call the clinic when the account has no linked record (403)', async () => {
    const { el } = await mount({
      appointments: async () => fail(403),
      options: async () => fail(403),
    });
    expect(el.textContent).toContain('Seu cadastro ainda não foi vinculado');
  });

  it('shows the error state with retry on a server error', async () => {
    const { el } = await mount({
      appointments: async () => fail(500),
      options: async () => ok([]),
    });
    expect(el.querySelector('app-error-state')).not.toBeNull();
  });

  it('lists upcoming with change actions and past without them', async () => {
    const { el } = await mount({
      appointments: async () =>
        ok([
          upcoming(),
          selfAppointment({
            id: 'old',
            startsAt: '2026-01-10T12:00:00Z',
            endsAt: '2026-01-10T12:30:00Z',
            status: 'Completed',
          }),
        ]),
      options: async () => ok([]),
    });
    expect(el.textContent).toContain('Próximas');
    expect(el.textContent).toContain('Anteriores');
    expect(button(el, 'Remarcar')).toBeDefined();
    expect(el.querySelectorAll('ion-button').length).toBeGreaterThan(1);
    expect(el.textContent).not.toContain('Dra. Bia'.toLowerCase());
  });

  it('hides change actions inside the notice and says to call the clinic', async () => {
    const { el } = await mount({
      appointments: async () =>
        ok([upcoming({ startsAt: SOON, endsAt: SOON, changeableUntil: '2020-01-01T00:00:00Z' })]),
      options: async () => ok([]),
    });
    expect(button(el, 'Remarcar')).toBeUndefined();
    expect(button(el, 'Cancelar consulta')).toBeUndefined();
    expect(el.textContent).toContain('Fora do prazo para mudar pelo app. Fale com a clínica.');
  });

  it('cancels after confirmation and reloads', async () => {
    const cancel = vi.fn(async () => ok(upcoming()));
    const appointments = vi.fn(async () => ok([upcoming()]));
    const { el, fixture } = await mount({ appointments, options: async () => ok([]), cancel });
    button(el, 'Cancelar consulta')!.click();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    expect(cancel).toHaveBeenCalledWith('a-1');
    expect(appointments).toHaveBeenCalledTimes(2);
    expect(el.textContent).toContain('Consulta cancelada.');
  });

  it('does nothing when the patient keeps the appointment', async () => {
    const cancel = vi.fn();
    const { el, fixture } = await mount(
      { appointments: async () => ok([upcoming()]), options: async () => ok([]), cancel },
      false,
    );
    button(el, 'Cancelar consulta')!.click();
    await fixture.whenStable();
    expect(cancel).not.toHaveBeenCalled();
  });

  it('on 422 self-service-notice shows the warning and removes the change buttons', async () => {
    const { el, fixture } = await mount({
      appointments: async () => ok([upcoming()]),
      options: async () => ok([]),
      cancel: async () => fail(422, 'self-service-notice'),
    });
    button(el, 'Cancelar consulta')!.click();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    expect(el.textContent).toContain('Fora do prazo para mudar pelo app');
    expect(button(el, 'Cancelar consulta')).toBeUndefined();
    expect(button(el, 'Remarcar')).toBeUndefined();
  });

  it('shows the unit phone from the 422 as a tel: link', async () => {
    const { el, fixture } = await mount({
      appointments: async () => ok([upcoming()]),
      options: async () => ok([]),
      cancel: async () => ({ ...fail(422, 'self-service-notice'), unitPhone: '+552733334444' }),
    });
    button(el, 'Cancelar consulta')!.click();
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    const link = el.querySelector<HTMLAnchorElement>('a[href^="tel:"]')!;
    expect(link.getAttribute('href')).toBe('tel:+552733334444');
    expect(link.textContent).toContain('(27) 3333-4444');
    expect(el.textContent).toContain('Fale com a clínica:');
  });

  it('shows the year only for a date outside the current year', async () => {
    const nextYear = `${new Date().getFullYear() + 1}-03-10T12:00:00Z`;
    const { el } = await mount({
      appointments: async () =>
        ok([
          upcoming({ id: 'x', startsAt: nextYear, endsAt: nextYear, changeableUntil: nextYear }),
        ]),
      options: async () => ok([]),
    });
    expect(el.querySelector('.when')!.textContent).toContain(String(new Date().getFullYear() + 1));
  });
});
