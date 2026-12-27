import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import {
  PatientSchedulingService,
  isNotice,
  isTaken,
  isUnlinked,
} from './patient-scheduling.service';
import { selfAppointment } from '../../../testing/msw/patient-scheduling';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): PatientSchedulingService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(PatientSchedulingService);
}

describe('PatientSchedulingService', () => {
  it('lists own appointments', async () => {
    server.use(
      http.get(`${API}/api/scheduling/me/appointments`, () =>
        HttpResponse.json([selfAppointment()]),
      ),
    );
    const result = await service().appointments();
    expect(result.ok && result.data[0].serviceName).toBe('Limpeza');
  });

  it('asks availability for a single local day', async () => {
    let url: URL | null = null;
    server.use(
      http.get(`${API}/api/scheduling/me/availability`, ({ request }) => {
        url = new URL(request.url);
        return HttpResponse.json({ slots: [] });
      }),
    );
    await service().availability('u-1', 'c-1', 's-1', '2026-12-30');
    expect(url!.searchParams.get('from')).toBe('2026-12-30');
    expect(url!.searchParams.get('to')).toBe('2026-12-30');
    expect(url!.searchParams.get('clinicianId')).toBe('c-1');
  });

  it('posts the booking and reads the 409 as taken', async () => {
    let body: unknown;
    server.use(
      http.post(`${API}/api/scheduling/me/appointments`, async ({ request }) => {
        body = await request.json();
        return HttpResponse.json({ code: 'slot_taken' }, { status: 409 });
      }),
    );
    const result = await service().book({
      unitId: 'u-1',
      clinicianId: 'c-1',
      serviceId: 's-1',
      startsAt: '2026-12-30T12:00:00Z',
    });
    expect(isTaken(result)).toBe(true);
    expect(body).toMatchObject({ unitId: 'u-1', serviceId: 's-1' });
  });

  it('recognises the 422 self-service-notice code on cancel and reschedule', async () => {
    server.use(
      http.post(`${API}/api/scheduling/me/appointments/a-1/cancel`, () =>
        HttpResponse.json({ code: 'self-service-notice' }, { status: 422 }),
      ),
      http.post(`${API}/api/scheduling/me/appointments/a-1/reschedule`, () =>
        HttpResponse.json({ code: 'other' }, { status: 422 }),
      ),
    );
    expect(isNotice(await service().cancel('a-1'))).toBe(true);
    expect(isNotice(await service().reschedule('a-1', '2026-12-31T12:00:00Z'))).toBe(false);
  });

  it('keeps the unit phone of the 422 notice', async () => {
    server.use(
      http.post(`${API}/api/scheduling/me/appointments/a-1/cancel`, () =>
        HttpResponse.json(
          { code: 'self-service-notice', unitPhone: '+552733334444' },
          { status: 422 },
        ),
      ),
    );
    const result = await service().cancel('a-1');
    expect(isNotice(result)).toBe(true);
    expect(!result.ok && result.unitPhone).toBe('+552733334444');
  });

  it('reads 403 as an account without a linked patient', async () => {
    server.use(
      http.get(
        `${API}/api/scheduling/me/appointments`,
        () => new HttpResponse(null, { status: 403 }),
      ),
    );
    expect(isUnlinked(await service().appointments())).toBe(true);
  });
});
