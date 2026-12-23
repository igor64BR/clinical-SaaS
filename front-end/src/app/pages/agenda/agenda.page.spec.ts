import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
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

async function render(query: Record<string, string>, list: () => Response | Promise<Response>) {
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
          snapshot: { data: {} },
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

  it('hides cancelled by default is requested from the API', async () => {
    let flag: string | null = 'unset';
    const el = await render({ d: '2026-12-22', v: 'dia' }, () => HttpResponse.json([]));
    expect(el.querySelector('.chip')?.getAttribute('aria-pressed')).toBe('false');
    server.use(
      http.get(`${API}/api/scheduling/appointments`, ({ request }) => {
        flag = new URL(request.url).searchParams.get('includeCancelled');
        return HttpResponse.json([]);
      }),
    );
    (el.querySelector('.chip') as HTMLButtonElement).click();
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
});
