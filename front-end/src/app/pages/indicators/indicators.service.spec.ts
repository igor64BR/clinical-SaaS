import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { IndicatorsService } from './indicators.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

describe('IndicatorsService', () => {
  beforeEach(() => client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) }));

  it('sends the period query', async () => {
    let url = '';
    server.use(
      http.get(`${API}/api/indicators`, ({ request }) => {
        url = request.url;
        return HttpResponse.json({ period: 'month' });
      }),
    );
    const result = await TestBed.inject(IndicatorsService).indicators({
      period: 'custom',
      from: '2026-12-01',
      to: '2026-12-05',
      serviceId: 's1',
    });
    expect(result.ok).toBe(true);
    const q = new URL(url).searchParams;
    expect(q.get('period')).toBe('custom');
    expect(q.get('from')).toBe('2026-12-01');
    expect(q.get('serviceId')).toBe('s1');
    expect(q.has('clinicianUserId')).toBe(false);
  });

  it('reports a 403', async () => {
    server.use(http.get(`${API}/api/indicators`, () => new HttpResponse(null, { status: 403 })));
    const result = await TestBed.inject(IndicatorsService).indicators({ period: 'month' });
    expect(result).toMatchObject({ ok: false, status: 403 });
  });

  it('puts preferences, dropping dates for presets', async () => {
    let body: Record<string, unknown> = {};
    server.use(
      http.put(`${API}/api/indicators/preferences`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json(body);
      }),
    );
    await TestBed.inject(IndicatorsService).savePreferences({
      period: 'quarter',
      from: '2026-01-01',
      to: '2026-01-02',
      clinicianUserId: '',
      serviceId: 's1',
    });
    expect(body).toEqual({
      period: 'quarter',
      clinicianUserId: null,
      serviceId: 's1',
      from: null,
      to: null,
    });
  });
});
