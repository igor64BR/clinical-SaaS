import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { translocoTesting } from '../../i18n/testing';
import { client } from '../../api/generated/client.gen';
import { API, unit } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { SlotPicker } from './slot-picker.component';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

describe('SlotPicker', () => {
  it('asks availability for the chosen day as dates (API contract: from/to are date, inclusive)', async () => {
    client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
    const queries: URLSearchParams[] = [];
    server.use(
      http.get(`${API}/api/units/unit-1`, () =>
        HttpResponse.json(unit({ timeZone: 'America/Sao_Paulo' })),
      ),
      http.get(`${API}/api/scheduling/availability`, ({ request }) => {
        queries.push(new URL(request.url).searchParams);
        return HttpResponse.json({
          unitId: 'unit-1',
          clinicianId: 'c-1',
          serviceId: 's-1',
          durationMinutes: 30,
          timeZone: 'America/Sao_Paulo',
          slots: [{ startsAt: '2027-03-01T12:00:00+00:00', endsAt: '2027-03-01T12:30:00+00:00' }],
        });
      }),
    );
    TestBed.configureTestingModule({ imports: [SlotPicker, translocoTesting()] });
    const fixture = TestBed.createComponent(SlotPicker);
    fixture.componentRef.setInput('unitId', 'unit-1');
    fixture.componentRef.setInput('clinicianId', 'c-1');
    fixture.componentRef.setInput('serviceId', 's-1');
    fixture.componentRef.setInput('date', '2027-03-01');
    fixture.detectChanges();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('09:00');
    });
    expect(queries[0].get('from')).toBe('2027-03-01');
    expect(queries[0].get('to')).toBe('2027-03-01');
  });
});
