import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { translocoTesting } from '../../i18n/testing';
import { client } from '../../api/generated/client.gen';
import { SessionStore } from '../../core/session/session.store';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { API, unit } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { ClinicianDirectory } from './clinician-directory.service';
import { ExpedientePage } from './expediente.page';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

const exception = {
  id: 'e-1',
  unitId: 'unit-1',
  clinicianId: 'c-1',
  date: '2026-12-25',
  start: null,
  end: null,
  reason: 'Natal',
};

interface Setup {
  permissions: string[];
  userId: string;
  hours?: { dayOfWeek: number; start: string; end: string }[];
  exceptions?: unknown[];
  confirm?: boolean;
}

async function render(setup: Setup) {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  const requests: { method: string; url: string; body?: unknown }[] = [];
  server.use(
    http.get(`${API}/api/units/unit-1`, () =>
      HttpResponse.json(unit({ timeZone: 'America/Sao_Paulo' })),
    ),
    http.get(`${API}/api/scheduling/working-hours`, () =>
      HttpResponse.json({
        unitId: 'unit-1',
        clinicianId: 'c-1',
        ranges: setup.hours ?? [{ dayOfWeek: 1, start: '08:00', end: '12:00' }],
      }),
    ),
    http.put(`${API}/api/scheduling/working-hours`, async ({ request }) => {
      const body = (await request.json()) as { ranges: unknown[] };
      requests.push({ method: 'PUT', url: request.url, body });
      return HttpResponse.json({ unitId: 'unit-1', clinicianId: 'c-1', ranges: body.ranges });
    }),
    http.get(`${API}/api/scheduling/exceptions`, () => HttpResponse.json(setup.exceptions ?? [])),
    http.delete(`${API}/api/scheduling/exceptions/:id`, ({ request }) => {
      requests.push({ method: 'DELETE', url: request.url });
      return new HttpResponse(null, { status: 204 });
    }),
  );
  const confirm = vi.fn(async () => setup.confirm ?? true);
  const perms = new Set(setup.permissions);
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([]),
      { provide: ConfirmDialogService, useValue: { confirm } },
      {
        provide: SessionStore,
        useValue: {
          activeUnit: signal({ id: 'unit-1', name: 'Centro', isActive: true }),
          context: signal({ user: { id: setup.userId, name: 'Eu' } }),
          hasPermission: (p: string) => perms.has(p),
          permissions: signal(perms),
        },
      },
      {
        provide: ClinicianDirectory,
        useValue: {
          list: async () => [
            { id: 'c-1', name: 'Dr. Bia' },
            { id: 'c-2', name: 'Dr. Caio' },
          ],
        },
      },
    ],
  });
  const fixture = TestBed.createComponent(ExpedientePage);
  fixture.detectChanges();
  const settle = async () => {
    await fixture.whenStable();
    await new Promise((r) => setTimeout(r, 50));
    fixture.detectChanges();
  };
  await settle();
  return { el: fixture.nativeElement as HTMLElement, fixture, requests, confirm, settle };
}

const admin = [
  'scheduling.read',
  'scheduling.write',
  'scheduling.write-unit',
  'scheduling.manage-hours',
];

describe('ExpedientePage', () => {
  it('lets the admin edit and save the week', async () => {
    const { el, requests, settle, fixture } = await render({
      permissions: admin,
      userId: 'u-admin',
    });
    expect(el.querySelectorAll('input[type="time"]').length).toBe(2);
    const end = el.querySelectorAll<HTMLInputElement>('input[type="time"]')[1];
    end.value = '13:00';
    end.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    const save = el.querySelector<HTMLElement>('.actions ion-button')!;
    save.click();
    await settle();
    expect(requests[0].body).toEqual({
      unitId: 'unit-1',
      clinicianId: 'c-1',
      ranges: [{ dayOfWeek: 1, start: '08:00', end: '13:00' }],
    });
    expect(el.textContent).toContain('Expediente salvo.');
  });

  it('blocks saving overlapping ranges and shows the message', async () => {
    const { el, requests, fixture, settle } = await render({
      permissions: admin,
      userId: 'u-admin',
      hours: [
        { dayOfWeek: 1, start: '08:00', end: '12:00' },
        { dayOfWeek: 1, start: '11:00', end: '14:00' },
      ],
    });
    expect(el.textContent).toContain('se sobrepõe');
    el.querySelector<HTMLElement>('.actions ion-button')!.click();
    await settle();
    fixture.detectChanges();
    expect(requests.length).toBe(0);
  });

  it('is read-only for the secretary', async () => {
    const { el } = await render({
      permissions: ['scheduling.read', 'scheduling.write', 'scheduling.write-unit'],
      userId: 's-1',
      exceptions: [exception],
    });
    expect(el.textContent).toContain('não alterar');
    expect(el.querySelectorAll('input[type="time"]').length).toBe(0);
    expect(el.textContent).toContain('08:00 – 12:00');
    expect(el.textContent).not.toContain('Salvar');
    expect(el.textContent).not.toContain('Nova exceção');
    expect(el.querySelector('.link--danger')).toBeNull();
  });

  it('limits a clinician to the own hours', async () => {
    const { el } = await render({
      permissions: ['scheduling.read', 'scheduling.write'],
      userId: 'c-1',
    });
    expect(el.querySelector('select')).toBeNull();
    expect(el.textContent).toContain('Dr. Bia');
    expect(el.querySelectorAll('input[type="time"]').length).toBe(2);
  });

  it('shows the empty state when there are no exceptions', async () => {
    const { el } = await render({ permissions: admin, userId: 'u-admin' });
    expect(el.textContent).toContain('Nenhuma exceção marcada.');
  });

  it('removes an exception only after the confirmation', async () => {
    const denied = await render({
      permissions: admin,
      userId: 'u-admin',
      exceptions: [exception],
      confirm: false,
    });
    denied.el.querySelector<HTMLElement>('.link--danger')!.click();
    await denied.settle();
    expect(denied.confirm).toHaveBeenCalled();
    expect(denied.requests.length).toBe(0);
  });

  it('deletes the exception when confirmed', async () => {
    const { el, requests, settle } = await render({
      permissions: admin,
      userId: 'u-admin',
      exceptions: [exception],
    });
    el.querySelector<HTMLElement>('.link--danger')!.click();
    await settle();
    expect(requests[0].method).toBe('DELETE');
    expect(requests[0].url).toContain('/exceptions/e-1');
    expect(el.textContent).toContain('Exceção removida.');
  });

  it('opens the create form with whole day by default', async () => {
    const { el, fixture } = await render({ permissions: admin, userId: 'u-admin' });
    const open = [...el.querySelectorAll<HTMLElement>('ion-button')].find((b) =>
      b.textContent?.includes('Nova exceção'),
    )!;
    open.click();
    fixture.detectChanges();
    expect(el.querySelector('input[type="date"]')).not.toBeNull();
    expect(el.textContent).toContain('Dia inteiro');
    expect(el.textContent).toContain('Bloquear a unidade inteira');
  });
});
