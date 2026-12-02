import { client } from './generated/client.gen';
import { postApiAuthLogin } from './generated/sdk.gen';
import type { SessionResponse } from './generated/types.gen';

describe('generated api client', () => {
  it('posts the login to the api path with the typed body', async () => {
    const session: SessionResponse = {
      accessToken: 'token',
      expiresInSeconds: 900,
      refreshToken: null,
      organizationId: null,
      unitId: null,
      organizations: [],
    };
    const fetchMock = vi.fn(
      async () =>
        new Response(JSON.stringify(session), {
          status: 200,
          headers: { 'content-type': 'application/json' },
        }),
    );
    client.setConfig({ baseUrl: 'http://localhost', fetch: fetchMock as unknown as typeof fetch });

    const result = await postApiAuthLogin({
      body: { email: 'a@b.test', password: 'secret-password' },
    });

    const request = (fetchMock.mock.calls[0] as unknown as [Request])[0];
    expect(new URL(request.url, 'http://localhost').pathname).toBe('/api/auth/login');
    expect(request.method).toBe('POST');
    expect(result.data?.accessToken).toBe('token');
  });
});
