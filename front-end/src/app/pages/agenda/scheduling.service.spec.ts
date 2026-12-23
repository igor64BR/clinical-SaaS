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
