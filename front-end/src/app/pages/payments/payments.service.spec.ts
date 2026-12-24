import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { PaymentsService } from './payments.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

describe('PaymentsService', () => {
  const service = new PaymentsService();
  beforeEach(() => client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) }));

  it('reads a charge, registers a payment and refunds with the contract paths', async () => {
    const seen: string[] = [];
    const body = { id: 'c-1', status: 'pending' };
    server.use(
      http.get(`${API}/api/payments/appointments/a-1`, () => {
        seen.push('get');
        return HttpResponse.json(body);
      }),
      http.post(`${API}/api/payments/appointments/a-1/payments`, async ({ request }) => {
        seen.push(JSON.stringify(await request.json()));
        return HttpResponse.json(body, { status: 201 });
      }),
      http.post(`${API}/api/payments/payments/p-1/refunds`, async ({ request }) => {
        seen.push(JSON.stringify(await request.json()));
        return HttpResponse.json(body, { status: 201 });
      }),
    );
    expect((await service.charge('a-1')).ok).toBe(true);
    expect(
      (
        await service.register('a-1', {
          method: 'cash',
          amountCents: 5000,
          note: null,
          receiptReference: null,
        })
      ).ok,
    ).toBe(true);
    expect((await service.refund('p-1', { amountCents: 100, reason: 'erro' })).ok).toBe(true);
    expect(seen).toEqual([
      'get',
      '{"method":"cash","amountCents":5000,"note":null,"receiptReference":null}',
      '{"amountCents":100,"reason":"erro"}',
    ]);
  });

  it('keeps the 422 field errors', async () => {
    server.use(
      http.post(`${API}/api/payments/appointments/a-1/payments`, () =>
        HttpResponse.json({ errors: { amountCents: ['above'] } }, { status: 422 }),
      ),
    );
    const result = await service.register('a-1', {
      method: 'cash',
      amountCents: 1,
      note: null,
      receiptReference: null,
    });
    expect(result).toMatchObject({ ok: false, status: 422, errors: { amountCents: ['above'] } });
  });

  it('sends the ledger query', async () => {
    let url = '';
    server.use(
      http.get(`${API}/api/payments/ledger`, ({ request }) => {
        url = request.url;
        return HttpResponse.json({
          page: 1,
          pageSize: 20,
          totalItems: 0,
          items: [],
          totalsByMethod: [],
        });
      }),
    );
    await service.ledger('unit-1', '2026-12-23T03:00:00Z', '2026-12-24T03:00:00Z', 2);
    const q = new URL(url).searchParams;
    expect([q.get('unitId'), q.get('page'), q.get('pageSize')]).toEqual(['unit-1', '2', '20']);
  });
});
