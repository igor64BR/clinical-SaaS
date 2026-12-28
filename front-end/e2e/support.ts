import { expect, type APIRequestContext, type Page } from '@playwright/test';

/** Helpers shared by the E2E specs: API tokens, sign-in and the scheduling fixture. */
/** Dev seed password (back-end/src/Clinical.DevSeed/README.md). Dev/test only. */
export const PASSWORD = process.env['E2E_PASSWORD'] ?? 'Password@123';
const LOGIN_RETRY_MS = 15_000;

const tokens = new Map<string, string>();

/** The API limits logins per IP (10/min): reuse tokens and wait out a 429. */
export async function apiToken(request: APIRequestContext, email: string): Promise<string> {
  const cached = tokens.get(email);
  if (cached) return cached;
  for (let attempt = 0; attempt < 4; attempt++) {
    const response = await request.post('/api/auth/login', { data: { email, password: PASSWORD } });
    if (response.status() === 429) {
      await new Promise((resolve) => setTimeout(resolve, LOGIN_RETRY_MS));
      continue;
    }
    expect(response.ok()).toBe(true);
    const { accessToken } = (await response.json()) as { accessToken: string };
    tokens.set(email, accessToken);
    return accessToken;
  }
  throw new Error(`login rate limited for ${email}`);
}

export function auth(token: string) {
  return { Authorization: `Bearer ${token}` };
}

export async function getJson<T>(
  request: APIRequestContext,
  token: string,
  url: string,
): Promise<T> {
  const response = await request.get(url, { headers: auth(token) });
  expect(response.ok(), url).toBe(true);
  return (await response.json()) as T;
}

export async function signIn(page: Page, email: string): Promise<void> {
  await page.goto('/entrar');
  for (let attempt = 0; attempt < 4; attempt++) {
    await page.getByLabel('E-mail').fill(email);
    await page.getByLabel('Senha', { exact: true }).fill(PASSWORD);
    await page.getByRole('button', { name: 'Entrar' }).click();
    try {
      await expect(page).toHaveURL(/\/app\//, { timeout: 10_000 });
      return;
    } catch {
      await page.waitForTimeout(LOGIN_RETRY_MS);
    }
  }
  await expect(page).toHaveURL(/\/app\//);
}

/** Day far ahead and random per run, so reruns never collide on the clinician's slots. */
export function futureDay(): string {
  const d = new Date();
  d.setDate(d.getDate() + 30 + Math.floor(Math.random() * 300));
  return d.toISOString().slice(0, 10);
}

export interface Fixture {
  unitId: string;
  clinicianId: string;
  serviceId: string;
  serviceName: string;
  patientId: string;
  patientName: string;
  day: string;
}

/** Availability set up through the real API: service, clinician link, working hours, patient. */
export async function setUp(request: APIRequestContext): Promise<Fixture> {
  const admin = await apiToken(request, 'admin@test.com');
  const secretary = await apiToken(request, 'secretaria@test.com');
  const clinician = await apiToken(request, 'clinico@test.com');
  const ctx = await getJson<{ activeUnit: { id: string } }>(request, secretary, '/api/me/context');
  const me = await getJson<{ user: { id: string } }>(request, clinician, '/api/me/context');
  const unitId = ctx.activeUnit.id;
  const clinicianId = me.user.id;
  const tag = Math.floor(Math.random() * 1e6);

  // Realistic name: it shows up in screenshots; the tag keeps it unique per run.
  const serviceName = `Limpeza dental ${tag}`;
  const service = await request.post('/api/catalog/services', {
    headers: auth(admin),
    data: { name: serviceName, durationMinutes: 30, price: 150 },
  });
  expect(service.status()).toBe(201);
  const { id: serviceId } = (await service.json()) as { id: string };
  const link = await request.put(`/api/catalog/services/${serviceId}/clinicians`, {
    headers: auth(admin),
    data: { unitId, clinicianIds: [clinicianId] },
  });
  expect(link.ok()).toBe(true);

  const ranges = [0, 1, 2, 3, 4, 5, 6].map((dayOfWeek) => ({
    dayOfWeek,
    start: '08:00',
    end: '12:00',
  }));
  // The clinician edits their own hours (admin's active unit may be another one).
  const hours = await request.put('/api/scheduling/working-hours', {
    headers: auth(clinician),
    data: { unitId, clinicianId, ranges },
  });
  expect(hours.ok(), await hours.text()).toBe(true);

  const patientName = `Paciente Agenda ${tag}`;
  const cpfBase = String(100_000_000 + tag)
    .split('')
    .map(Number);
  const digit = (list: number[]) => {
    const sum = list.reduce((acc, n, i) => acc + n * (list.length + 1 - i), 0);
    const rest = (sum * 10) % 11;
    return rest === 10 ? 0 : rest;
  };
  const d1 = digit(cpfBase);
  const cpf = [...cpfBase, d1, digit([...cpfBase, d1])].join('');
  const patient = await request.post('/api/patients', {
    headers: auth(secretary),
    data: {
      fullName: patientName,
      socialName: null,
      cpf,
      birthDate: '1990-05-10',
      email: null,
      mobile: `119${String(10_000_000 + tag).slice(-8)}`,
      address: null,
      guardianPatientId: null,
    },
  });
  expect(patient.status(), await patient.text()).toBe(201);
  const { id: patientId } = (await patient.json()) as { id: string };

  return { unitId, clinicianId, serviceId, serviceName, patientId, patientName, day: futureDay() };
}

export async function slots(
  request: APIRequestContext,
  f: Fixture,
  day: string,
): Promise<string[]> {
  const token = await apiToken(request, 'secretaria@test.com');
  const { slots: list } = await getJson<{ slots: { startsAt: string }[] }>(
    request,
    token,
    `/api/scheduling/availability?unitId=${f.unitId}&clinicianId=${f.clinicianId}&serviceId=${f.serviceId}&from=${day}&to=${day}`,
  );
  return list.map((s) => s.startsAt);
}

export async function cancel(request: APIRequestContext, token: string, id: string): Promise<void> {
  const response = await request.post(`/api/scheduling/appointments/${id}/cancel`, {
    headers: auth(token),
    data: { cancelledBy: 'clinic', reason: 'Limpeza do teste' },
  });
  expect(response.ok(), await response.text()).toBe(true);
}
