import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { registryMember } from '../../../testing/msw/team';
import { client } from '../../api/generated/client.gen';
import { TeamService } from './team.service';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): TeamService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(TeamService);
}

describe('TeamService', () => {
  it('lists members', async () => {
    server.use(
      http.get(`${API}/api/professional-registries`, () => HttpResponse.json([registryMember()])),
    );
    const result = await service().list();
    expect(result).toMatchObject({ ok: true, data: [{ fullName: 'Dra. Camila Rocha' }] });
  });

  it('saves CRO and UF trimmed, then validates and inactivates by user id', async () => {
    const seen: string[] = [];
    let body: unknown;
    server.use(
      http.put(`${API}/api/professional-registries/u-1`, async ({ request }) => {
        body = await request.json();
        seen.push('save');
        return HttpResponse.json(registryMember());
      }),
      http.post(`${API}/api/professional-registries/u-1/validate`, () => {
        seen.push('validate');
        return HttpResponse.json(registryMember({ status: 'active' }));
      }),
      http.post(`${API}/api/professional-registries/u-1/inactivate`, () => {
        seen.push('inactivate');
        return HttpResponse.json(registryMember({ status: 'inactive' }));
      }),
    );
    const team = service();
    await team.save('u-1', ' 12345 ', 'ES');
    expect(body).toEqual({ number: '12345', uf: 'ES' });
    expect(await team.validate('u-1')).toMatchObject({ ok: true, data: { status: 'active' } });
    expect(await team.inactivate('u-1')).toMatchObject({ ok: true, data: { status: 'inactive' } });
    expect(seen).toEqual(['save', 'validate', 'inactivate']);
  });

  it('reports 403 for a non-admin', async () => {
    server.use(
      http.get(`${API}/api/professional-registries`, () => new HttpResponse(null, { status: 403 })),
    );
    expect(await service().list()).toMatchObject({ ok: false, status: 403 });
  });
});
