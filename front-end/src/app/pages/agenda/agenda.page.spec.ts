import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { BehaviorSubject } from 'rxjs';
import { translocoTesting } from '../../i18n/testing';
import { client } from '../../api/generated/client.gen';
import { SessionStore } from '../../core/session/session.store';
import { API, unit } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { appointment } from '../../../testing/msw/scheduling';
import { AgendaPage } from './agenda.page';
import { ClinicianDirectory } from './clinician-directory.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

let lastFixture: ComponentFixture<AgendaPage>;

async function render(
  query: Record<string, string>,
  list: () => Response | Promise<Response>,
  mine = false,
) {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  server.use(
    http.get(`${API}/api/units/unit-1`, () =>
      HttpResponse.json(unit({ timeZone: 'America/Sao_Paulo' })),
    ),
    http.get(`${API}/api/scheduling/appointments`, () => list()),
  );
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([]),
      {
        provide: ActivatedRoute,
        useValue: {
          snapshot: { data: { mine } },
          queryParamMap: new BehaviorSubject(convertToParamMap(query)),
        },
      },
      {
        provide: SessionStore,
        useValue: {
          activeUnit: signal({ id: 'unit-1', name: 'Centro', isActive: true }),
          context: signal({ user: { id: 'c-1' } }),
          hasPermission: () => true,
          permissions: signal(new Set(['scheduling.write'])),
        },
      },
      {
        provide: ClinicianDirectory,
        useValue: { list: async () => [{ id: 'c-1', name: 'Dr. Bia' }] },
      },
    ],
  });
  const fixture = TestBed.createComponent(AgendaPage);
  lastFixture = fixture;
  fixture.detectChanges();
  await fixture.whenStable();
  await new Promise((r) => setTimeout(r, 250));
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('AgendaPage', () => {
  it('shows the empty state with the new appointment action', async () => {
    const el = await render({ d: '2026-12-22', v: 'dia' }, () => HttpResponse.json([]));
    expect(el.textContent).toContain('Nenhuma consulta neste dia');
    expect(el.querySelector('app-empty-state ion-button')?.textContent).toContain('Nova consulta');
  });

  it('shows time in the unit zone, social name and status without clinical data', async () => {
    const el = await render({ d: '2026-12-22', v: 'dia' }, () =>
      HttpResponse.json([
        appointment({
          status: 'Confirmed',
          patient: { id: 'p-1', fullName: 'Ana Lima', socialName: 'Ani', mobile: '+5511999990000' },
        }),
      ]),
    );
    const item = el.querySelector('.item')!;
    expect(item.textContent).toContain('09:00');
    expect(item.textContent).toContain('Ani');
    expect(item.textContent).not.toContain('Ana Lima');
    expect(item.textContent).not.toContain('99999');
    expect(item.textContent).toContain('Limpeza');
    expect(item.querySelector('.badge--success')).not.toBeNull();
  });

  it('shows an error with retry when the list fails', async () => {
    const el = await render(
      { d: '2026-12-22', v: 'dia' },
      () => new HttpResponse(null, { status: 500 }),
    );
    expect(el.querySelector('app-error-state [role=alert]')).not.toBeNull();
  });

  it('asks the API for cancelled appointments once the option is on', async () => {
    let flag: string | null = 'unset';
    await render({ d: '2026-12-22', v: 'dia' }, () => HttpResponse.json([]));
    server.use(
      http.get(`${API}/api/scheduling/appointments`, ({ request }) => {
        flag = new URL(request.url).searchParams.get('includeCancelled');
        return HttpResponse.json([]);
      }),
    );
    // The checkbox lives in the options popover; its handler is what the menu calls.
    (lastFixture.componentInstance as unknown as { setCancelled(v: boolean): void }).setCancelled(
      true,
    );
    await new Promise((r) => setTimeout(r, 250));
    expect(flag).toBe('true');
  });

  it('week view groups appointments by day', async () => {
    const el = await render({ d: '2026-12-22', v: 'semana' }, () =>
      HttpResponse.json([
        appointment(),
        appointment({
          id: 'a-2',
          startsAt: '2026-12-23T12:00:00Z',
          endsAt: '2026-12-23T12:30:00Z',
        }),
      ]),
    );
    expect(el.querySelectorAll('.week__day')).toHaveLength(7);
    expect(el.querySelectorAll('.week__day:not(.week__day--empty) .item')).toHaveLength(2);
  });

  it('month view shows one count per day', async () => {
    const el = await render({ d: '2026-12-22', v: 'mes' }, () =>
      HttpResponse.json([appointment(), appointment({ id: 'a-2' })]),
    );
    expect(el.querySelectorAll('.month__day')).toHaveLength(31);
    expect(el.querySelector('.dot')?.textContent?.trim()).toBe('2');
  });

  it('puts the day in the title of "Minha agenda" and drops the period line', async () => {
    const el = await render({ d: '2026-12-23', v: 'dia' }, () => HttpResponse.json([]), true);
    expect(el.querySelector('h1')?.textContent?.trim()).toBe('Minha agenda · Qua, 23 dez');
    expect(el.querySelector('.period')).toBeNull();
  });

  it('shows the view switch as a radiogroup with the current view checked', async () => {
    const el = await render({ d: '2026-12-22', v: 'semana' }, () => HttpResponse.json([]));
    const checked = el.querySelector('[role="radio"][aria-checked="true"]');
    expect(checked?.textContent?.trim()).toBe('Semana');
  });

  it('gives every row a chevron', async () => {
    const el = await render({ d: '2026-12-22', v: 'dia' }, () =>
      HttpResponse.json([appointment()]),
    );
    expect(el.querySelector('.item__chevron')).not.toBeNull();
  });
});
