import AxeBuilder from '@axe-core/playwright';
import { expect, type APIRequestContext, type Page, test } from '@playwright/test';

/** Dev seed password (back-end/src/Clinical.DevSeed/README.md). Dev/test only; never logged. */
const PASSWORD = process.env['E2E_PASSWORD'] ?? 'Password@123';
const SHOTS = process.env['E2E_SHOTS_DIR'] ?? 'e2e/.results';
const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];
const LOGIN_RETRY_MS = 15_000;
const NO_ACCESS = 'Você não tem acesso a este prontuário';

const tokens = new Map<string, string>();

/** The API limits logins per IP (10/min): reuse tokens and wait out a 429. */
async function apiToken(request: APIRequestContext, email: string): Promise<string> {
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

const auth = (token: string) => ({ Authorization: `Bearer ${token}` });

async function getJson<T>(request: APIRequestContext, token: string, url: string): Promise<T> {
  const response = await request.get(url, { headers: auth(token) });
  expect(response.ok(), url).toBe(true);
  return (await response.json()) as T;
}

async function signIn(page: Page, email: string): Promise<void> {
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

/** Screenshot (light and dark) and axe scan of the current screen. */
async function audit(page: Page, name: string, project: string): Promise<void> {
  for (const theme of ['light', 'dark'] as const) {
    await page.evaluate((dark) => {
      document.documentElement.classList.toggle('ion-palette-dark', dark);
      document.documentElement.classList.toggle('dark', dark);
    }, theme === 'dark');
    await page.waitForTimeout(500);
    await page.screenshot({
      path: `${SHOTS}/prontuario-${name}-${project}-${theme}.png`,
      fullPage: true,
    });
    const result = await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze();
    expect(result.violations.map((v) => `${v.id}: ${v.help}`)).toEqual([]);
  }
}

function cpfFrom(seed: number): string {
  const base = String(100_000_000 + seed)
    .split('')
    .map(Number);
  const digit = (list: number[]) => {
    const rest = (list.reduce((acc, n, i) => acc + n * (list.length + 1 - i), 0) * 10) % 11;
    return rest === 10 ? 0 : rest;
  };
  const d1 = digit(base);
  return [...base, d1, digit([...base, d1])].join('');
}

interface Fixture {
  patientId: string;
  patientName: string;
}

/**
 * Patient plus one appointment with the clinician (RN-23 scope), all through the real API:
 * a clinician only reaches the record of a patient they have an appointment with.
 */
async function setUp(request: APIRequestContext): Promise<Fixture> {
  const admin = await apiToken(request, 'admin@test.com');
  const secretary = await apiToken(request, 'secretaria@test.com');
  const clinician = await apiToken(request, 'clinico@test.com');
  const { activeUnit } = await getJson<{ activeUnit: { id: string } }>(
    request,
    secretary,
    '/api/me/context',
  );
  const { user } = await getJson<{ user: { id: string } }>(request, clinician, '/api/me/context');
  const tag = Math.floor(Math.random() * 1e6);

  const service = await request.post('/api/catalog/services', {
    headers: auth(admin),
    data: { name: `Consulta Prontuário ${tag}`, durationMinutes: 30, price: 100 },
  });
  const { id: serviceId } = (await service.json()) as { id: string };
  await request.put(`/api/catalog/services/${serviceId}/clinicians`, {
    headers: auth(admin),
    data: { unitId: activeUnit.id, clinicianIds: [user.id] },
  });
  const ranges = [0, 1, 2, 3, 4, 5, 6].map((dayOfWeek) => ({
    dayOfWeek,
    start: '08:00',
    end: '12:00',
  }));
  await request.put('/api/scheduling/working-hours', {
    headers: auth(clinician),
    data: { unitId: activeUnit.id, clinicianId: user.id, ranges },
  });

  const patientName = `Paciente Prontuário ${tag}`;
  const patient = await request.post('/api/patients', {
    headers: auth(secretary),
    data: {
      fullName: patientName,
      socialName: null,
      cpf: cpfFrom(tag),
      birthDate: '1990-05-10',
      email: null,
      mobile: `119${String(10_000_000 + tag).slice(-8)}`,
      address: null,
      guardianPatientId: null,
    },
  });
  expect(patient.status(), await patient.text()).toBe(201);
  const { id: patientId } = (await patient.json()) as { id: string };

  const day = new Date(Date.now() + (30 + Math.floor(Math.random() * 600)) * 86_400_000)
    .toISOString()
    .slice(0, 10);
  const { slots } = await getJson<{ slots: { startsAt: string }[] }>(
    request,
    secretary,
    `/api/scheduling/availability?unitId=${activeUnit.id}&clinicianId=${user.id}&serviceId=${serviceId}&from=${day}&to=${day}`,
  );
  const booked = await request.post('/api/scheduling/appointments', {
    headers: auth(secretary),
    data: {
      unitId: activeUnit.id,
      clinicianId: user.id,
      patientId,
      serviceId,
      startsAt: slots[0].startsAt,
      confirmed: true,
    },
  });
  expect(booked.status(), await booked.text()).toBe(201);
  return { patientId, patientName };
}

test.describe('Prontuário ponta a ponta', () => {
  let f: Fixture;

  test.beforeAll(async ({ request }) => {
    f = await setUp(request);
  });

  test('clínico registra evolução, adendo e anamnese', async ({ page }, info) => {
    test.setTimeout(150_000);
    const project = info.project.name;
    await signIn(page, 'clinico@test.com');
    await page.goto(`/app/pacientes/${f.patientId}`);
    await page.getByRole('link', { name: 'Prontuário' }).click();
    await expect(page).toHaveURL(new RegExp(`/pacientes/${f.patientId}/prontuario$`));
    await expect(page.getByText('Nenhum registro clínico ainda')).toBeVisible();
    await audit(page, 'lista-vazia', project);

    await page.getByRole('link', { name: 'Nova evolução' }).first().click();
    await page.getByRole('button', { name: 'Salvar evolução' }).click();
    await expect(page.getByText('Descreva a evolução')).toBeVisible();
    await page.getByRole('textbox', { name: /^Evolução/ }).fill('Paciente relata dor no dente 36.');
    await audit(page, 'nova-evolucao', project);
    await page.getByRole('button', { name: 'Salvar evolução' }).click();
    await expect(page).toHaveURL(new RegExp(`/prontuario$`));
    await expect(
      page.getByRole('region', { name: 'Evoluções' }).locator('.card').first(),
    ).toContainText('Paciente relata dor no dente 36.');

    await page.getByRole('region', { name: 'Evoluções' }).locator('.card').first().click();
    await expect(page.getByText('Paciente relata dor no dente 36.')).toBeVisible();
    await expect(page.getByRole('button', { name: /Editar|Apagar/ })).toHaveCount(0);
    await audit(page, 'evolucao', project);
    await page.getByRole('button', { name: 'Adicionar adendo' }).click();
    await page.getByLabel('Motivo').fill('Corrigir dente');
    await page.getByLabel('Texto do adendo').fill('O dente correto é o 46.');
    await audit(page, 'adendo', project);
    await page.getByRole('button', { name: 'Salvar adendo' }).click();
    await expect(page.locator('.addendum')).toContainText('O dente correto é o 46.');
    await expect(page.getByText('Paciente relata dor no dente 36.')).toBeVisible();

    await page.goto(`/app/pacientes/${f.patientId}/prontuario`);
    await page.getByRole('link', { name: 'Preencher anamnese' }).click();
    await expect(page.getByText('Modelo provisório').first()).toBeVisible();
    await page.getByLabel('Queixa principal').fill('Dor ao mastigar');
    await page.getByLabel('Alergias').fill('Penicilina');
    await audit(page, 'anamnese', project);
    await page.getByRole('button', { name: 'Salvar anamnese' }).click();
    await expect(page).toHaveURL(new RegExp(`/prontuario$`));
    await expect(page.locator('app-alert-banner').first()).toContainText('Penicilina');
    await audit(page, 'lista', project);
  });

  test('secretário não vê o botão e a URL direta mostra sem acesso', async ({ page }, info) => {
    const clinicalCalls: string[] = [];
    page.on(
      'request',
      (r) => r.url().includes('/api/medical-records') && clinicalCalls.push(r.url()),
    );
    await signIn(page, 'secretaria@test.com');
    await page.goto(`/app/pacientes/${f.patientId}`);
    await expect(page.getByRole('heading', { name: f.patientName })).toBeVisible({
      timeout: 30_000,
    });
    await expect(page.getByRole('link', { name: 'Prontuário' })).toHaveCount(0);

    await page.goto(`/app/pacientes/${f.patientId}/prontuario`);
    await expect(page.getByText(NO_ACCESS)).toBeVisible({ timeout: 30_000 });
    await expect(page.getByText('Nenhum registro clínico ainda')).toHaveCount(0);
    await audit(page, 'sem-acesso', info.project.name);
    expect(clinicalCalls).toEqual([]);
  });
});
