import AxeBuilder from '@axe-core/playwright';
import { expect, type APIRequestContext, type Page, test } from '@playwright/test';

/** Dev seed password (back-end/src/Clinical.DevSeed/README.md). Dev/test only; never logged. */
const PASSWORD = process.env['E2E_PASSWORD'] ?? 'Password@123';
const SHOTS = process.env['E2E_SHOTS_DIR'] ?? 'e2e/.results';
const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];
const LOGIN_RETRY_MS = 15_000;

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

/** Screenshot (light and dark) and axe scan of the current screen; leaves the light theme on. */
async function audit(page: Page, name: string, project: string): Promise<void> {
  for (const theme of ['light', 'dark'] as const) {
    await page.evaluate((dark) => {
      document.documentElement.classList.toggle('ion-palette-dark', dark);
      document.documentElement.classList.toggle('dark', dark);
    }, theme === 'dark');
    await page.waitForTimeout(500);
    await page.screenshot({ path: `${SHOTS}/pagamentos-${name}-${project}-${theme}.png` });
    const result = await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze();
    expect(
      result.violations.map(
        (v) => `${v.id}: ${v.help} ${v.nodes.map((n) => n.target).join(' | ')} [${theme}]`,
      ),
    ).toEqual([]);
  }
  await page.evaluate(() => {
    document.documentElement.classList.remove('ion-palette-dark', 'dark');
  });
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

const PATIENTS = [
  'Marina Albuquerque Teixeira',
  'Ricardo Menezes Prado',
  'Helena Castro Barros',
  'Otávio Nogueira Lima',
  'Beatriz Salgado Freitas',
];

const SERVICES = [
  'Avaliação odontológica',
  'Consulta de retorno',
  'Profilaxia e orientação',
  'Avaliação ortodôntica',
  'Consulta de urgência',
  'Revisão de tratamento',
  'Consulta de prevenção',
  'Avaliação periodontal',
  'Limpeza com aplicação de flúor',
  'Consulta de planejamento',
];

interface Fixture {
  patientName: string;
  appointmentId: string;
}

/** Service (R$ 150), patient and a confirmed appointment, all through the real API. */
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

  // Realistic names; a name taken by an earlier run answers 409, so try the next one.
  let service = await request.post('/api/catalog/services', {
    headers: auth(admin),
    data: { name: SERVICES[0], durationMinutes: 30, price: 150 },
  });
  for (const name of SERVICES.slice(1)) {
    if (service.status() !== 409) break;
    service = await request.post('/api/catalog/services', {
      headers: auth(admin),
      data: { name, durationMinutes: 30, price: 150 },
    });
  }
  // Long-lived local databases can exhaust the list; fall back to a numbered name.
  for (let n = 2; service.status() === 409 && n < 50; n++) {
    service = await request.post('/api/catalog/services', {
      headers: auth(admin),
      data: { name: `${SERVICES[0]} ${n}`, durationMinutes: 30, price: 150 },
    });
  }
  expect(service.status(), await service.text()).toBe(201);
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

  const patientName = PATIENTS[tag % PATIENTS.length];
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
  const { id: appointmentId } = (await booked.json()) as { id: string };
  return { patientName, appointmentId };
}

test.describe('Pagamentos ponta a ponta', () => {
  let f: Fixture;

  test.beforeAll(async ({ request }) => {
    f = await setUp(request);
  });

  test('secretaria registra parcial, quita e estorna', async ({ page }, info) => {
    test.setTimeout(180_000);
    const project = info.project.name;
    await signIn(page, 'secretaria@test.com');
    await page.goto(`/app/agenda/${f.appointmentId}`);

    const panel = page.getByRole('region', { name: 'Pagamento', exact: true });
    const dialog = page.locator('ion-modal.show-modal');
    await expect(panel.getByText('Pendente', { exact: true })).toBeVisible();
    await expect(panel.getByText('Nenhum pagamento registrado.')).toBeVisible();
    await audit(page, 'consulta-pendente', project);

    // Above the balance: server answers 422 and the form stays open.
    await panel.getByRole('button', { name: 'Registrar pagamento' }).click();
    await expect(dialog.getByRole('heading', { name: 'Registrar pagamento' })).toBeVisible();
    const amount = dialog.getByLabel('Valor (R$)');
    await expect(amount).toHaveValue('150,00');
    await amount.fill('');
    await amount.pressSequentially('20000');
    await expect(amount).toHaveValue('200,00');
    await dialog.getByRole('button', { name: 'Registrar', exact: true }).click();
    await expect(dialog.getByText('O valor é maior que o saldo da consulta.')).toBeVisible();
    await expect(amount).toHaveValue('200,00');

    // Partial payment.
    await amount.fill('');
    await amount.pressSequentially('5000');
    await expect(amount).toHaveValue('50,00');
    await dialog.getByLabel('Comprovante (opcional)').fill('REC-1042');
    await audit(page, 'registrar', project);
    await dialog.getByRole('button', { name: 'Registrar', exact: true }).click();
    await expect(dialog).toBeHidden();
    await expect(panel.getByText('Parcial', { exact: true })).toBeVisible();
    const sums = (label: string) => panel.locator('dl > div').filter({ hasText: label });
    await expect(sums('Pago')).toContainText('R$ 50,00');
    await expect(sums('Saldo')).toContainText('R$ 100,00');
    await audit(page, 'consulta-parcial', project);

    // Pay off: the amount comes prefilled with the balance.
    await panel.getByRole('button', { name: 'Registrar pagamento' }).click();
    await expect(dialog.getByLabel('Valor (R$)')).toHaveValue('100,00');
    await dialog.getByRole('button', { name: 'Registrar', exact: true }).click();
    await expect(dialog).toBeHidden();
    await expect(panel.getByText('Pago', { exact: true }).first()).toBeVisible();
    await expect(panel.getByText('Parcial', { exact: true })).toBeHidden();
    await expect(sums('Saldo')).toContainText('R$ 0,00');
    await expect(panel.getByRole('button', { name: 'Registrar pagamento' })).toBeHidden();

    // Refund with a reason and a confirmation step.
    const list = panel.getByRole('list', { name: 'Pagamentos' });
    await list.getByRole('listitem').first().getByRole('button', { name: 'Estornar' }).click();
    await expect(dialog.getByRole('heading', { name: 'Estornar pagamento' })).toBeVisible();
    const submit = dialog.getByRole('button', { name: 'Estornar', exact: true });
    await expect(submit).toBeDisabled();
    await dialog.getByLabel('Motivo', { exact: false }).fill('Cobrança em duplicidade');
    await expect(submit).toBeEnabled();
    await submit.click();
    await expect(dialog.getByRole('heading', { name: 'Confirmar estorno?' })).toBeVisible();
    await audit(page, 'estorno-confirmar', project);
    await dialog.getByRole('button', { name: 'Confirmar estorno' }).click();
    await expect(dialog).toBeHidden();
    await expect(panel.getByText('Parcialmente estornado', { exact: true })).toBeVisible();
    await expect(panel.getByText('Estorno: Cobrança em duplicidade')).toBeVisible();
    await audit(page, 'consulta-estornada', project);

    // Ledger: today's entries, then an empty period.
    await page.goto('/app/financeiro');
    const main = page.getByRole('main');
    await expect(main.getByRole('heading', { name: 'Financeiro' })).toBeVisible();
    await expect(main.getByText(f.patientName).first()).toBeVisible();
    await audit(page, 'financeiro', project);
    // Yesterday must not list this test's appointment. When the run crosses midnight
    // (America/Sao_Paulo) another project's payments land there, so the period may
    // legitimately have entries: check the reloaded ledger, not the empty state.
    const yesterday = page.waitForResponse(
      (r) => r.url().includes('/api/payments/ledger') && r.request().method() === 'GET',
    );
    await main.getByRole('radio', { name: 'Ontem' }).click();
    const ledger = await yesterday;
    expect(ledger.status()).toBe(200);
    const { items } = (await ledger.json()) as { items: { appointmentId: string }[] };
    expect(items.map((i) => i.appointmentId)).not.toContain(f.appointmentId);
    await expect(main.getByRole('radio', { name: 'Ontem' })).toBeChecked();
    if (items.length === 0) {
      await expect(main.getByText('Sem lançamentos no período.')).toBeVisible();
    }
    await audit(page, 'financeiro-ontem', project);
  });

  test('clínico não vê painel, menu nem chama a API de pagamentos', async ({ page }, info) => {
    test.setTimeout(120_000);
    const paymentCalls: string[] = [];
    page.on('request', (r) => {
      if (r.url().includes('/api/payments')) paymentCalls.push(r.url());
    });
    await signIn(page, 'clinico@test.com');
    await page.goto(`/app/agenda/${f.appointmentId}`);
    await expect(page.getByText(f.patientName).first()).toBeVisible();
    await expect(page.getByRole('region', { name: 'Pagamento', exact: true })).toHaveCount(0);
    await expect(page.getByRole('link', { name: 'Financeiro' })).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Registrar pagamento' })).toHaveCount(0);
    await page.waitForTimeout(1500);
    expect(paymentCalls, info.project.name).toEqual([]);
  });
});

test.describe('Estornos pendentes no Financeiro', () => {
  let f: Fixture;

  test.beforeAll(async ({ request }) => {
    f = await setUp(request);
    const secretary = await apiToken(request, 'secretaria@test.com');
    const paid = await request.post(`/api/payments/appointments/${f.appointmentId}/payments`, {
      headers: auth(secretary),
      data: { method: 'pix_offline', amountCents: 15000, note: null, receiptReference: null },
    });
    expect(paid.ok(), await paid.text()).toBe(true);
    const cancelled = await request.post(`/api/scheduling/appointments/${f.appointmentId}/cancel`, {
      headers: auth(secretary),
      data: { cancelledBy: 'clinic', reason: 'Dentista indisponível' },
    });
    expect(cancelled.ok(), await cancelled.text()).toBe(true);
  });

  test('secretaria vê o contador, abre a lista e estorna pré-preenchido', async ({
    page,
  }, info) => {
    test.setTimeout(180_000);
    const project = info.project.name;
    await signIn(page, 'secretaria@test.com');
    await page.goto('/app/financeiro');
    const main = page.getByRole('main');
    const region = main.getByRole('region', { name: 'Estornos pendentes' });
    await expect(region.getByText(/estornos? pendentes?/).first()).toBeVisible();
    await audit(page, 'estornos-pendentes', project);

    await region.getByRole('button', { name: 'Ver pendentes' }).click();
    const cards = region.getByRole('listitem');
    await expect(cards.first()).toBeVisible();
    const before = await cards.count();
    const card = region.getByRole('listitem').filter({ hasText: f.patientName }).first();
    await expect(card).toContainText('A devolver: R$ 150,00');
    await audit(page, 'estornos-pendentes-lista', project);

    await card.getByRole('button', { name: 'Estornar' }).click();
    await expect(card.getByLabel('Valor a estornar (R$)')).toHaveValue('150,00');
    await expect(card.getByLabel('Motivo', { exact: false })).toHaveValue(
      'Consulta cancelada pela clínica',
    );
    await audit(page, 'estornos-pendentes-estornar', project);
    await card.getByRole('button', { name: 'Estornar', exact: true }).click();
    await card.getByRole('button', { name: 'Confirmar estorno' }).click();
    await expect(page.getByText('Estorno registrado.')).toBeVisible();
    if (before > 1) await expect(cards).toHaveCount(before - 1);
  });
});
