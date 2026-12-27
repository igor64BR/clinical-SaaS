import { TestBed } from '@angular/core/testing';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { API } from '../../../testing/msw/fixtures';
import { handlers } from '../../../testing/msw/handlers';
import { client } from '../../api/generated/client.gen';
import { getApiMedicalRecordsByPatientId } from '../../api/generated/sdk.gen';
import { createSessionFetch } from './api-client';
import { InMemoryRefreshTokenStore, REFRESH_TOKEN_STORE } from './refresh-token-store';
import { RegistryBlockService } from './registry-block.service';
import { SessionStore } from './session.store';

const server = setupServer(...handlers);
beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

function setup(): RegistryBlockService {
  TestBed.configureTestingModule({
    providers: [{ provide: REFRESH_TOKEN_STORE, useClass: InMemoryRefreshTokenStore }],
  });
  const block = TestBed.inject(RegistryBlockService);
  client.setConfig({
    baseUrl: API,
    fetch: createSessionFetch(
      TestBed.inject(SessionStore),
      (...a) => globalThis.fetch(...a),
      block,
    ),
  });
  return block;
}

const forbidden = (body: object) =>
  http.get(`${API}/api/medical-records/p-1`, () => HttpResponse.json(body, { status: 403 }));

describe('registry block', () => {
  it('flags the 403 professional_registry_inactive and keeps the body readable', async () => {
    const block = setup();
    server.use(forbidden({ status: 403, code: 'professional_registry_inactive' }));
    const result = await getApiMedicalRecordsByPatientId({ path: { patientId: 'p-1' } });
    expect(result.response?.status).toBe(403);
    expect(block.blocked()).toBe(true);
    block.dismiss();
    expect(block.blocked()).toBe(false);
  });

  it('ignores any other 403', async () => {
    const block = setup();
    server.use(forbidden({ status: 403, title: 'Forbidden' }));
    await getApiMedicalRecordsByPatientId({ path: { patientId: 'p-1' } });
    expect(block.blocked()).toBe(false);
  });
});
