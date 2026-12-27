import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { client } from '../../api/generated/client.gen';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { PublicOrganizationService } from './public-organization.service';
import { publicOrganization } from './public-organization.fixtures';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function service(): PublicOrganizationService {
  client.setConfig({ baseUrl: API, fetch: (...a) => globalThis.fetch(...a) });
  return TestBed.inject(PublicOrganizationService);
}

const route = `${API}/api/public/organizations/:slug`;

describe('PublicOrganizationService', () => {
  it('returns the page on 200', async () => {
    let slug: unknown;
    server.use(
      http.get(route, ({ params }) => {
        slug = params['slug'];
        return HttpResponse.json(publicOrganization());
      }),
    );
    const result = await service().load('sorriso');
    expect(slug).toBe('sorriso');
    expect(result.kind === 'ok' && result.page.name).toBe('Clínica Sorriso');
  });

  it.each([
    [404, 'not-found'],
    [429, 'rate-limited'],
    [500, 'error'],
  ])('maps %s to %s', async (status, kind) => {
    server.use(http.get(route, () => new HttpResponse(null, { status })));
    expect((await service().load('x')).kind).toBe(kind);
  });

  it('maps a network failure to error', async () => {
    server.use(http.get(route, () => HttpResponse.error()));
    expect((await service().load('x')).kind).toBe('error');
  });
});
