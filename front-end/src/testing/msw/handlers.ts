import { http, HttpResponse } from 'msw';
import type {
  GetApiMeContextResponse,
  GetApiUnitsResponse,
  PostApiAuthLoginResponse,
  PostApiAuthRefreshResponse,
  PostApiUnitsResponse,
} from '../../app/api/generated/types.gen';
import { API, context, session, unit } from './fixtures';

/** Default handlers typed by the generated client: a contract change breaks the type check. */
export const handlers = [
  http.post<never, never, PostApiAuthLoginResponse>(`${API}/api/auth/login`, () =>
    HttpResponse.json(session()),
  ),
  http.post<never, never, PostApiAuthRefreshResponse>(`${API}/api/auth/refresh`, () =>
    HttpResponse.json(session({ accessToken: 'access-2' })),
  ),
  http.get<never, never, GetApiMeContextResponse>(`${API}/api/me/context`, () =>
    HttpResponse.json(context()),
  ),
  http.get<never, never, GetApiUnitsResponse>(`${API}/api/units`, () =>
    HttpResponse.json([unit(), unit({ id: 'unit-2', name: 'Bairro', isActive: false })]),
  ),
  http.post<never, never, PostApiUnitsResponse>(`${API}/api/units`, () =>
    HttpResponse.json(unit({ id: 'unit-3' }), { status: 201 }),
  ),
];
