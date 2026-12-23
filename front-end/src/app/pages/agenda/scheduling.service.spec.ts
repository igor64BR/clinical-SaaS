import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API, unit } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { appointment } from '../../../testing/msw/scheduling';
import { SchedulingService, isConflict } from './scheduling.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): SchedulingService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(SchedulingService);
}

describe('SchedulingService', () => {
  it('reads the unit time zone once and caches it', async () => {
    let calls = 0;
    server.use(
      http.get(`${API}/api/units/unit-1`, () => {
        calls++;
        return HttpResponse.json(unit({ timeZone: 'America/Manaus' }));
      }),
    );
    const svc = service();
    expect(await svc.timeZoneOf('unit-1')).toBe('America/Manaus');
    expect(await svc.timeZoneOf('unit-1')).toBe('America/Manaus');
    expect(calls).toBe(1);
  });

  it('falls back to Sao Paulo when the unit cannot be read', async () => {
    server.use(http.get(`${API}/api/units/unit-9`, () => new HttpResponse(null, { status: 500 })));
    expect(await service().timeZoneOf('unit-9')).toBe('America/Sao_Paulo');
  });

  it('sends the window, clinician and cancelled flag to the list', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/scheduling/appointments`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json([appointment()]);
      }),
    );
    const result = await service().list('unit-1', 'F', 'T', 'c-1', true);
    expect(result.ok).toBe(true);
    expect(url!.searchParams.get('unitId')).toBe('unit-1');
    expect(url!.searchParams.get('clinicianId')).toBe('c-1');
    expect(url!.searchParams.get('includeCancelled')).toBe('true');
  });

  it('omits clinician and cancelled flag when not set', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/scheduling/appointments`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json([]);
      }),
    );
    await service().list('unit-1', 'F', 'T');
    expect(url!.searchParams.has('clinicianId')).toBe(false);
    expect(url!.searchParams.has('includeCancelled')).toBe(false);
  });

  it('keeps only active services', async () => {
    server.use(
      http.get(`${API}/api/catalog/services`, () =>
        HttpResponse.json([
          { id: 's-1', name: 'A', durationMinutes: 30, price: 1, isActive: true, clinicians: [] },
          { id: 's-2', name: 'B', durationMinutes: 30, price: 1, isActive: false, clinicians: [] },
        ]),
      ),
    );
    const result = await service().services();
    expect(result.ok && result.data.map((s) => s.id)).toEqual(['s-1']);
  });

  it('flags a 409 as a conflict on create', async () => {
    server.use(
      http.post(`${API}/api/scheduling/appointments`, () =>
        HttpResponse.json({ code: 'slot_taken' }, { status: 409 }),
      ),
    );
    const result = await service().create({
      unitId: 'unit-1',
      clinicianId: 'c-1',
      patientId: 'p-1',
      serviceId: 's-1',
      startsAt: '2026-12-22T12:00:00Z',
      confirmed: false,
    });
    expect(result.ok).toBe(false);
    expect(isConflict(result)).toBe(true);
  });

  it('cancels with the reason as the clinic', async () => {
    let body: unknown;
    server.use(
      http.post(`${API}/api/scheduling/appointments/a-1/cancel`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json(appointment({ status: 'CancelledByClinic' }));
      }),
    );
    await service().cancel('a-1', 'Paciente avisou');
    expect(body).toEqual({ cancelledBy: 'clinic', reason: 'Paciente avisou' });
  });
});

describe('SchedulingService hours and exceptions', () => {
  it('reads the weekly hours of a clinician', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/scheduling/working-hours`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({
          unitId: 'unit-1',
          clinicianId: 'c-1',
          ranges: [{ dayOfWeek: 1, start: '08:00', end: '12:00' }],
        });
      }),
    );
    const result = await service().hours('unit-1', 'c-1');
    expect(result.ok && result.data.ranges.length).toBe(1);
    expect(url!.searchParams.get('clinicianId')).toBe('c-1');
  });

  it('puts the whole week and reports a 400 with its errors', async () => {
    let body: unknown;
    server.use(
      http.put(`${API}/api/scheduling/working-hours`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json(
          { errors: { ranges: ['Ranges of the same day must not overlap.'] } },
          { status: 400 },
        );
      }),
    );
    const result = await service().saveHours('unit-1', 'c-1', [
      { dayOfWeek: 1, start: '08:00', end: '12:00' },
    ]);
    expect(body).toEqual({
      unitId: 'unit-1',
      clinicianId: 'c-1',
      ranges: [{ dayOfWeek: 1, start: '08:00', end: '12:00' }],
    });
    expect(!result.ok && result.status).toBe(400);
    expect(!result.ok && result.errors['ranges']).toBeTruthy();
  });

  it('lists, creates and deletes exceptions', async () => {
    const calls: string[] = [];
    server.use(
      http.get(`${API}/api/scheduling/exceptions`, ({ request }) => {
        calls.push(`list ${new URL(request.url).searchParams.get('from')}`);
        return HttpResponse.json([]);
      }),
      http.post(`${API}/api/scheduling/exceptions`, () => {
        calls.push('create');
        return HttpResponse.json(
          {
            id: 'e-1',
            unitId: 'unit-1',
            clinicianId: null,
            date: '2026-12-25',
            start: null,
            end: null,
            reason: null,
          },
          { status: 201 },
        );
      }),
      http.delete(`${API}/api/scheduling/exceptions/e-1`, () => {
        calls.push('delete');
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const svc = service();
    expect((await svc.exceptions('unit-1', '2026-12-23', '2027-12-23')).ok).toBe(true);
    expect(
      (
        await svc.createException({
          unitId: 'unit-1',
          clinicianId: null,
          date: '2026-12-25',
          start: null,
          end: null,
          reason: null,
        })
      ).ok,
    ).toBe(true);
    expect((await svc.deleteException('e-1')).ok).toBe(true);
    expect(calls).toEqual(['list 2026-12-23', 'create', 'delete']);
  });
});
