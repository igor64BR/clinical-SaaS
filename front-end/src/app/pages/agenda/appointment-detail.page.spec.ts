import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { translocoTesting } from '../../i18n/testing';
import { client } from '../../api/generated/client.gen';
import { SessionStore } from '../../core/session/session.store';
import { API, unit } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { appointment } from '../../../testing/msw/scheduling';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { AppointmentDetailPage } from './appointment-detail.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const confirm = vi.fn(async () => false);

async function render(permissions: string[], status: string, data: Record<string, unknown> = {}) {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  server.use(
    http.get(`${API}/api/units/unit-1`, () =>
      HttpResponse.json(unit({ timeZone: 'America/Sao_Paulo' })),
    ),
    http.get(`${API}/api/scheduling/appointments/a-1`, () =>
      HttpResponse.json(appointment({ status })),
    ),
  );
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([]),
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { paramMap: new Map([['id', 'a-1']]), data } },
      },
      { provide: ConfirmDialogService, useValue: { confirm } },
      {
        provide: SessionStore,
        useValue: {
          activeUnit: signal({ id: 'unit-1', name: 'Centro', isActive: true }),
          hasPermission: (p: string) => permissions.includes(p),
        },
      },
    ],
  });
  const fixture = TestBed.createComponent(AppointmentDetailPage);
  fixture.detectChanges();
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.context')).not.toBeNull();
  });
  const el = fixture.nativeElement as HTMLElement;
  const bar = () =>
    [...el.querySelectorAll('app-action-bar ion-button')].map((b) => b.textContent?.trim());
  return { fixture, el, bar };
}

describe('AppointmentDetailPage', () => {
  it('shows context on top: patient, day and time in pt-BR, service, status', async () => {
    const { el } = await render(['scheduling.write'], 'AwaitingConfirmation');
    const ctx = el.querySelector('.context')!.textContent!;
    expect(ctx).toContain('Ana Lima');
    expect(ctx).toContain('terça-feira, 22 de dezembro');
    expect(ctx).toContain('09:00–09:30');
    expect(ctx).toContain('Limpeza');
    expect(ctx).toContain('Agendada');
  });

  it('front desk: Confirmar, Remarcar, Cancelar and no clinical link (LGPD)', async () => {
    const { el, bar } = await render(['scheduling.write'], 'AwaitingConfirmation');
    expect(bar()).toEqual(['Confirmar', 'Remarcar', 'Cancelar']);
    expect(el.querySelector('.links')).toBeNull();
  });

  it('clinician: Falta and Marcar realizada in the bar, links in the middle', async () => {
    const { el, bar } = await render(['scheduling.write', 'medical-records.read'], 'Confirmed');
    expect(bar()).toEqual(['Falta', 'Marcar realizada']);
    const links = [...el.querySelectorAll('.links a')].map((a) => a.textContent?.trim());
    expect(links).toEqual(['Prontuário', 'Evolução desta consulta']);
  });

  it('back goes to Agenda, or to Minha agenda when opened from it', async () => {
    const agenda = await render(['scheduling.read'], 'Confirmed');
    expect(agenda.el.querySelector('app-inner-header a')?.getAttribute('href')).toBe('/app/agenda');
    TestBed.resetTestingModule();
    const mine = await render(['scheduling.read'], 'Confirmed', { mine: true });
    expect(mine.el.querySelector('app-inner-header a')?.getAttribute('href')).toBe(
      '/app/minha-agenda',
    );
  });

  it('read-only role gets no bar', async () => {
    const { bar } = await render(['scheduling.read'], 'Confirmed');
    expect(bar()).toEqual([]);
  });

  it('cancel asks for confirmation first and stays in view when declined', async () => {
    const { fixture, el } = await render(['scheduling.write'], 'AwaitingConfirmation');
    const cancel = [...el.querySelectorAll<HTMLElement>('app-action-bar ion-button')].find(
      (b) => b.textContent?.trim() === 'Cancelar',
    )!;
    cancel.click();
    await vi.waitFor(() => expect(confirm).toHaveBeenCalledOnce());
    fixture.detectChanges();
    expect(el.querySelector('textarea')).toBeNull();
  });
});
